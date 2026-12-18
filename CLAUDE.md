# Znatiželja (radni naziv): aplikacija za dnevno učenje

Web aplikacija (mobile-first, dostupna s svakog uređaja) za brzo bilježenje pitanja i tema koje ti padnu na pamet. Upišeš pitanje, LLM vrati kratak odgovor i resurse, a po želji dublji odgovor. Naziv je privremen.

Jezik sučelja: hrvatski. Jezik koda, tablica i identifikatora: engleski.

## Odluke (već donesene)

- MVP je samo: brzi unos pitanja + AI odgovor + resursi + Elaboriraj + potpitanja + povijest + profil.
- Stack (ažurirano 2026-12-18): **Blazor WebAssembly (.NET 10, C#)** na GitHub Pages + **Firebase na besplatnom Spark planu** (Auth s Googleom, Firestore, Firebase AI Logic za Gemini). Zamjenjuje raniji plan (.NET minimal API + SQLite), a potom i Supabase, jer GitHub Pages poslužuje samo statične datoteke, a Firebase AI Logic ne traži vlastiti server.
  - Sva logika je u C#: ekrani su `.razor` s code-behindom (`*.razor.cs`), servisi u C#. Kod je u `src/Curiosity/`, slojevi: `Domain/` (modeli, sučelja, čista pravila), `Services/`, `Data/Mock/` (demo), `Data/Firebase/`, `Pages/`, `Layout/`. Ekrani i servisi ovise samo o sučeljima `IAuthService`, `IThreadRepository`, `ILlmProvider`.
  - Firebase nema .NET SDK za preglednik, pa C# zove tanki JS most `wwwroot/js/firebase-bridge.js` (Firebase JS SDK s gstatic CDN-a, verzija zakucana). Most ima samo primitivne operacije (prijava, Firestore, Gemini); prompti i mapiranje su u C#.
  - **Demo način:** ako su `apiKey`, `projectId`, `appId` u `wwwroot/firebase-config.json` prazni, `Program.cs` registrira mock implementacije. Firebase web konfiguracija je javna po dizajnu i smije u repozitorij.
  - Sve u pregledniku je javno, pa **nikakav tajni ključ nije u kodu**: Gemini ključ drži Firebase AI Logic, a zloupotrebu ograničava **App Check** (reCAPTCHA Enterprise za web; obavezan za AI Logic). Pristup podacima čuvaju Security Rules (`firestore.rules`): svatko samo `users/{svoj uid}/...`.
  - **Ne koristiti Cloud Functions ni išta što traži Blaze plan / karticu.** Spark ograničenja: 20 000 upisa i 50 000 čitanja Firestorea dnevno; nakon prekoračenja usluga staje.
  - Objava: GitHub Actions (`.github/workflows/deploy.yml`) objavljuje na Pages (`https://egreblo.github.io/LearningApp/`); repozitorij mora biti javan. Postavljanje Firebasea: `docs/POSTAVLJANJE.md`.
  - Korisnikov raniji projekt Outfit Tracker (`pametni-ormar`, React + Supabase) koristi isti obrazac objave na Pages, vidi njegov `docs/POSTAVLJANJE.md`.
- LLM: besplatna razina nekog API-ja (npr. Gemini). Prije implementacije provjeri aktualne uvjete i limite besplatne razine. Bez plaćanja, ni za razvojnog korisnika ni za krajnje korisnike.
- LLM se poziva isključivo preko sučelja `ILlmProvider`, da se pružatelj može zamijeniti bez prepisivanja aplikacije. Polje `model` u porukama bilježi što je generiralo odgovor.
- Prijava: Google (OAuth). Gumbi Apple i e-pošta postoje u dizajnu, ali nisu u MVP-u dok se ne odluči drugačije.
- Korisnici NE koriste svoje ChatGPT/Claude račune; to je razmotreno i odbačeno za MVP. Kasnija opcija: "donesi svoj API ključ".

## Ekrani (dizajn je gotov i odobren za MVP)

1. Prijava: logo, naslov "Zapiši pitanje. Nauči više o tome.", gumb "Nastavi s Googleom".
2. Početna: popis prijašnjih pitanja grupiran po danima (Danas / Jučer / Ranije); red = naslov, jednoredni isječak odgovora, tema · vrijeme. Klik otvara pitanje. Gumb "Novo pitanje". Avatar vodi na profil.
3. Pitanje i odgovor (chat-stil): korisnik upiše pitanje ili samo temu; ispod se pojavi kratak odgovor (maks. 2 do 3 rečenice), zatim "Resursi", gumb "Elaboriraj" (traži dulji odgovor, mijenja se u "Sažmi"), polje za potpitanje ili novu temu.
4. Profil: ime i e-pošta, statistika (Pitanja, Teme, Dana zaredom), heatmapa "Aktivni dani" (zadnjih 12 tjedana), interesi (chipovi + "Dodaj"), Odjava.

Vizualni stil "Papir": vrlo minimalan, bez jarkih boja.
- pozadina `#FAF8F5`, tekst `#1F1D1A`, prigušeni tekst `#6B665E`, linije `#E7E2DA`, obrub `#D9D3C9`, površina `#FFFFFF`, meka ispuna `#F0ECE5`
- glavni akcent je tinta `#1F1D1A` (primarni gumb tamni), radijus 6px
- font Inter (400 i 500), sentence case, ikone obrisne (stroke)
Referentni HTML/CSS ekrana nalazi se u artifactu "Aplikacija za dnevno učenje: ekrani" (ako ga korisnik doda u repo, u `design/`).

## Model podataka

Svi id-evi su UUID, vremena u UTC.

Konceptualni model (domena u C#: `Domain/Models.cs`): korisnik 1..n tema, 1..n pitanja (threads); tema 1..n pitanja; pitanje 1..n poruka; poruka 1..n resursa; korisnik n..m tema (interesi). Poruka: `role` (`user` | `assistant`), `kind` (`question` | `short` | `long` | `followup`), `content`, `model`, `created_at`. Resurs: `title`, `url`, `domain`.

Firestore (sve pod `users/{uid}/`, vremena su ISO-8601 UTC stringovi fiksnog oblika, id-evi UUID):
- `topics/{id}`: name, nameKey (mala slova, za traženje)
- `threads/{id}`: topicId, topicName, title, snippet (kratki odgovor), createdAt, updatedAt (naslov teme i isječak su denormalizirani da popis treba jedan upit)
- `threads/{id}/messages/{id}`: role, kind, content, model, createdAt, resources[] (ugrađeni)
- `activity/{yyyy-MM}`: stamps[] (vremena poruka; iz njih se računaju aktivni dani i niz)
- dokument korisnika `users/{uid}`: interestTopicIds[]

Statistike profila se računaju upitima: broj pitanja iz `threads`, broj tema iz `topics`, aktivni dani i dani zaredom iz `activity` (čista logika u `Services/ActivityCalculator.cs`).

## LLM ponašanje

- Novo pitanje: jedan poziv koji vraća strukturirani JSON: `topic` (kratki naziv teme), `title` (kratki naslov), `short_answer` (maks. 2 do 3 rečenice, na hrvatskom), `resources[]` (title, source, query; vidi Resursi). Aplikacija povezuje `topic` s postojećom temom korisnika ili stvara novu. Tako pitanja ostaju razvrstana bez dodatne logike.
- Elaboriraj: ZASEBAN poziv (ne dobiva se odmah uz kratki odgovor; cilj je manje tokena). Šalje pitanje i kratki odgovor kao kontekst i sprema novu poruku `kind = long`. Optimizacija tokena je kasniji posao.
- Potpitanje: nova poruka `followup` u istom threadu, s povijesti threada kao kontekstom (ograniči duljinu konteksta).
- Resursi: LLM često izmisli URL-ove, a bez servera ih ne možemo provjeriti (CORS). Zato model NE vraća URL-ove: za svaki resurs vraća `title`, `source` (jedno od `wikipedia`, `britannica`, `khanacademy`, `youtube`) i `query`, a adresu pretrage slaže `Domain/ResourceSearchLinks.cs`. Resursi su dakle predložene pretrage na poznatim stranicama, i uvijek vode na valjanu stranicu. `ResourceMapper` dodatno odbacuje sve što nije http(s).

## Izvan MVP-a (kasnije)

- Dnevne zanimljivosti prema interesima
- Generiranje kvizova iz odabranih tema
- Povezivanje novih pitanja s ranijim pitanjima
- Prijava Appleom i e-poštom
- "Donesi svoj API ključ"
- PWA / instalacija na početni zaslon

## Predloženi redoslijed rada

1. Skeleton Blazor WASM projekta. (GOTOVO: `src/Curiosity`.)
2. Ekrani (Razor komponente) i servisi s mock podacima. (GOTOVO.)
3. Objava na GitHub Pages. (GOTOVO: https://egreblo.github.io/LearningApp/.)
4. Firebase: Auth, Firestore i Firebase AI Logic iza postojećih sučelja. (Kod napisan; čeka korisnikov Firebase projekt i provjeru uživo, vidi `docs/POSTAVLJANJE.md`.)
5. Rukovanje greškama i limitima LLM-a i Firestorea (besplatna razina ima kvote).

## Pravila rada

- Prije većih odluka (framework za frontend, odabir LLM-a, struktura projekta) kratko predloži opcije i pričekaj odgovor. Korisnik želi sudjelovati u odlukama, ne dobiti sve odjednom.
- Drži MVP malim; ne dodaj značajke iz popisa "Izvan MVP-a".
- Ne spremaj API ključeve u repozitorij; koristi konfiguraciju okoline.
