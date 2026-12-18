# Postavljanje: Firebase i GitHub Pages

Bez ikakvog podešavanja aplikacija radi u **demo načinu** (mock podaci, bez prave prijave).
Za pravu prijavu, bazu i Gemini podesi Firebase, redom ispod. Sve je na besplatnom **Spark** planu:
**ne povezuj Cloud Billing račun** (Cloud Functions ti ne trebaju).

## 1. Firebase projekt

1. [console.firebase.google.com](https://console.firebase.google.com) → **Add project**. Google Analytics ti ne treba.
2. **Project settings → General → Your apps → Web (`</>`)**: registriraj web aplikaciju (bez Firebase Hostinga).
   Kopiraj `firebaseConfig` vrijednosti u [src/Curiosity/wwwroot/firebase-config.json](../src/Curiosity/wwwroot/firebase-config.json):
   `apiKey`, `authDomain`, `projectId`, `appId` (i po želji `storageBucket`, `messagingSenderId`).
   Te vrijednosti su javne po dizajnu, smiju u repozitorij. Sigurnost čine Security Rules i App Check.

## 2. Prijava (Google)

1. **Build → Authentication → Get started → Sign-in method → Google → Enable** (upiši e-poštu za podršku).
2. **Authentication → Settings → Authorized domains → Add domain**: `egreblo.github.io`
   (`localhost` je već na popisu).

## 3. Baza (Firestore)

1. **Build → Firestore Database → Create database**. Regija: `eur3` (Europe) zbog GDPR-a. Mod: *production*.
2. Pravila: u mapi projekta pokreni
   ```powershell
   npx firebase-tools login
   npx firebase-tools deploy --only firestore:rules --project <projectId>
   ```
   ili zalijepi sadržaj [firestore.rules](../firestore.rules) u **Firestore → Rules → Publish**.
   Bez toga nitko (ni ti) ne može čitati ni pisati podatke.

> Spark ograničenja: 20 000 upisa i 50 000 čitanja dnevno, 1 GiB. Kad se prekorači, usluga staje do idućeg razdoblja.

## 4. Gemini (Firebase AI Logic)

1. **Build → AI Logic → Get started** i odaberi **Gemini Developer API**. Ne treba kartica.
2. Model je u `aiModel` u `firebase-config.json` (zadano `gemini-4-hydrogen`). Mora biti model
   za koji na stranici [Firebase AI Logic modeli](https://firebase.google.com/docs/ai-logic/models)
   piše da naplata nije potrebna.
3. **App Check je obavezan** za Firebase AI Logic. Za web je potreban **reCAPTCHA Enterprise**:
   1. **Build → App Check → Apps → tvoja web aplikacija → reCAPTCHA Enterprise** i slijedi čarobnjak
      (stvara se score-based ključ; domena `egreblo.github.io`).
   2. Upiši ključ u `appCheckSiteKey` u `firebase-config.json`.
   3. Na Spark planu su dostupni samo neki pragovi rizika (npr. 0.1, 0.3, 0.7, 0.9); ostavi zadani ili najbliži.
4. **Lokalni razvoj:** pri prvom pokretanju na `localhost` u konzoli preglednika se ispiše *debug token*.
   Upiši ga u **App Check → Apps → Manage debug tokens**.

## 5. Pokretanje i objava

```powershell
dotnet run --project src/Curiosity
```

`git push` na `main` pokreće `.github/workflows/deploy.yml` (testovi, build, objava).
U repozitoriju mora biti **Settings → Pages → Source: GitHub Actions**.
Adresa: `https://egreblo.github.io/LearningApp/`.

## Česti problemi

| Simptom | Uzrok / rješenje |
|---|---|
| Aplikacija i dalje pokazuje mock podatke | `apiKey`, `projectId` ili `appId` u `firebase-config.json` su prazni |
| "Prijava nije uspjela" | popup blokiran; ili `egreblo.github.io` nije u Authorized domains; ili Google provider nije uključen |
| `Missing or insufficient permissions` | pravila nisu objavljena (korak 3.2) |
| `PERMISSION_DENIED ... enforce Firebase App Check` pri pitanju | App Check nije postavljen ili debug token nije dodan (korak 4) |
| Greška kvote pri pitanju | dosegnut limit besplatne razine Gemini API-ja; pričekaj ili promijeni `aiModel` |
