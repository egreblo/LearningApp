// Tanki most prema Firebase JS SDK-u. Sva logika aplikacije ostaje u C#;
// ovdje su samo primitivne operacije (prijava, Firestore, Gemini) bez znanja o domeni.
// SDK se učitava s Googleova CDN-a (službeni način bez bundlera); verzija 13.5.1 je zakucana
// u svakom importu (pri nadogradnji zamijeni je u svih pet).

import { initializeApp } from "https://www.gstatic.com/firebasejs/13.5.1/firebase-app.js";
import {
    getAuth, onAuthStateChanged, signInWithPopup, GoogleAuthProvider, signOut,
} from "https://www.gstatic.com/firebasejs/13.5.1/firebase-auth.js";
import {
    getFirestore, doc, collection, getDoc, getDocs, setDoc, updateDoc, writeBatch,
    query, orderBy, limit, where, arrayUnion,
} from "https://www.gstatic.com/firebasejs/13.5.1/firebase-firestore.js";
import {
    initializeAppCheck, ReCaptchaEnterpriseProvider,
} from "https://www.gstatic.com/firebasejs/13.5.1/firebase-app-check.js";
import {
    getAI, getGenerativeModel, GoogleAIBackend, Schema,
} from "https://www.gstatic.com/firebasejs/13.5.1/firebase-ai.js";

let config, auth, db, ai;

export function init(cfg) {
    config = cfg;
    const app = initializeApp({
        apiKey: cfg.apiKey,
        authDomain: cfg.authDomain,
        projectId: cfg.projectId,
        appId: cfg.appId,
        storageBucket: cfg.storageBucket || undefined,
        messagingSenderId: cfg.messagingSenderId || undefined,
    });

    // App Check štiti Gemini kvotu od zlouporabe. Lokalno koristi debug token
    // (ispisuje se u konzoli; upiši ga u Firebase konzolu: App Check > Manage debug tokens).
    if (location.hostname === "localhost" || location.hostname === "127.0.0.1") {
        self.FIREBASE_APPCHECK_DEBUG_TOKEN = true;
    }
    if (cfg.appCheckSiteKey) {
        initializeAppCheck(app, {
            provider: new ReCaptchaEnterpriseProvider(cfg.appCheckSiteKey),
            isTokenAutoRefreshEnabled: true,
        });
    }

    auth = getAuth(app);
    db = getFirestore(app);
    ai = getAI(app, { backend: new GoogleAIBackend() });
}

// ---------- Prijava ----------

function toUser(user) {
    return user ? { uid: user.uid, name: user.displayName, email: user.email } : null;
}

// Zove C# metodu OnAuthChanged pri prvom stanju i svakoj promjeni prijave.
export function onAuthChanged(dotnetRef) {
    onAuthStateChanged(auth, (user) => dotnetRef.invokeMethodAsync("OnAuthChanged", toUser(user)));
}

export async function signIn() {
    await signInWithPopup(auth, new GoogleAuthProvider());
}

export async function signOutUser() {
    await signOut(auth);
}

// ---------- Firestore ----------
// Svi putovi su relativni na users/{uid}/, pa korisnik nikad ne dodiruje tuđe podatke
// (to dodatno osiguravaju i Firestore Security Rules).

function userPath(rel) {
    const user = auth.currentUser;
    if (!user) throw new Error("Korisnik nije prijavljen.");
    return rel ? `users/${user.uid}/${rel}` : `users/${user.uid}`;
}

// {"$arrayUnion": [...]} u podacima postaje arrayUnion(...), ostalo se šalje kako jest.
function encode(data) {
    const out = {};
    for (const [key, value] of Object.entries(data)) {
        out[key] = value && typeof value === "object" && "$arrayUnion" in value
            ? arrayUnion(...value["$arrayUnion"])
            : value;
    }
    return out;
}

export async function list(path, opts) {
    const constraints = [];
    if (opts?.where) constraints.push(where(opts.where[0], opts.where[1], opts.where[2]));
    if (opts?.orderBy) constraints.push(orderBy(opts.orderBy, opts.direction === "desc" ? "desc" : "asc"));
    if (opts?.limit) constraints.push(limit(opts.limit));
    const snapshot = await getDocs(query(collection(db, userPath(path)), ...constraints));
    return snapshot.docs.map((d) => ({ id: d.id, ...d.data() }));
}

export async function get(path) {
    const snapshot = await getDoc(doc(db, userPath(path)));
    return snapshot.exists() ? { id: snapshot.id, ...snapshot.data() } : null;
}

export async function set(path, data, merge) {
    await setDoc(doc(db, userPath(path)), encode(data), { merge: !!merge });
}

// ops: [{ op: "set" | "update", path, data, merge }]; sve ili ništa.
export async function batch(ops) {
    const b = writeBatch(db);
    for (const o of ops) {
        const ref = doc(db, userPath(o.path));
        if (o.op === "update") b.update(ref, encode(o.data));
        else b.set(ref, encode(o.data), { merge: !!o.merge });
    }
    await b.commit();
}

// ---------- Gemini (Firebase AI Logic) ----------

// Opis sheme iz C#-a: { type: "object"|"array"|"string", properties, optional, items, enum }.
function toSchema(d) {
    switch (d.type) {
        case "object": {
            const properties = {};
            for (const [key, value] of Object.entries(d.properties)) properties[key] = toSchema(value);
            return Schema.object({ properties, optionalProperties: d.optional ?? [] });
        }
        case "array":
            return Schema.array({ items: toSchema(d.items) });
        case "string":
            return d.enum ? Schema.enumString({ enum: d.enum }) : Schema.string();
        default:
            throw new Error(`Nepoznat tip sheme: ${d.type}`);
    }
}

// Vraća tekst odgovora; ako je zadana shema, tekst je JSON koji je prati.
export async function generate(prompt, systemInstruction, schema) {
    const generationConfig = schema
        ? { responseMimeType: "application/json", responseSchema: toSchema(schema) }
        : {};
    const model = getGenerativeModel(ai, {
        model: config.aiModel,
        systemInstruction,
        generationConfig,
    });
    const result = await model.generateContent(prompt);
    return result.response.text();
}
