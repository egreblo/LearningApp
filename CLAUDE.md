# Znatiželja (radni naziv): aplikacija za dnevno učenje

Web aplikacija (mobile-first, dostupna s svakog uređaja) za brzo bilježenje pitanja i tema koje ti padnu na pamet. Upišeš pitanje, LLM vrati kratak odgovor i resurse, a po želji dublji odgovor. Naziv je privremen.

Jezik sučelja: hrvatski. Jezik koda, tablica i identifikatora: engleski.

## Odluke (već donesene)

- MVP je samo: brzi unos pitanja + AI odgovor + resursi + Elaboriraj + potpitanja + povijest + profil.
- Stack (ažurirano 2026-12-18): **Blazor WebAssembly (.NET 10, C#)** na GitHub Pages + **Supabase** (Postgres, Google Auth, Edge Function). Zamjenjuje raniji plan (.NET minimal API + SQLite + zasebni frontend), jer GitHub Pages poslužuje samo statične datoteke.
  - Sva logika je u C#: ekrani su `.razor` s code-behindom (`*.razor.cs`), servisi i handleri u C#. Kod je u `src/Curiosity/`, slojevi: `Domain/` (modeli i sučelja), `Services/`, `Data/` (Supabase), `Pages/`, `Layout/`.
  - Sve što radi u pregledniku je javno, pa **tajni ključ (Gemini) nikad nije u C# kodu ni u repozitoriju**. Jedina serverska točka je mala Supabase Edge Function (TypeScript, u `supabase/functions/`) koja drži ključ kao secret i proslijedi zahtjev LLM-u. C# `ILlmProvider` implementacija zove nju s Supabase JWT-om.
  - Podaci: C# klijent (`supabase-csharp`, prije korištenja provjeriti podršku za Blazor WASM i Google OAuth) čita i piše izravno u Postgres, a Row Level Security osigurava da svatko vidi samo svoje.
  - Objava: GitHub Actions (`.github/workflows/deploy.yml`) objavljuje na Pages; repozitorij mora biti javan. Supabase URL i anon ključ su javni po dizajnu (GitHub *Variables*); `service_role` ključ nikad u aplikaciji.
  - Isti obrazac objave i Supabasea koristi korisnikov projekt Outfit Tracker (`pametni-ormar`, React), vidi njegov `docs/POSTAVLJANJE.md`.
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

- `profiles` (zamjenjuje `users`; prijavu vodi Supabase `auth.users`): id (= auth.users.id), email, name, created_at
- `topics`: id, user_id (FK), name
- `threads`: id, user_id (FK), topic_id (FK), title, created_at, updated_at
- `messages`: id, thread_id (FK), role (`user` | `assistant`), kind (`question` | `short` | `long` | `followup`), content, model, created_at
- `resources`: id, message_id (FK), title, url, domain
- `user_interests`: user_id (FK), topic_id (FK)

Veze: user 1..n threads, user 1..n topics, topic 1..n threads, thread 1..n messages, message 1..n resources, user n..m topics (interesi).

Statistike profila se računaju upitima, bez posebnih tablica: broj pitanja iz `threads`, broj tema iz `topics`, aktivni dani iz datuma u `messages` grupiranih po danu, dani zaredom iz tih datuma.

## LLM ponašanje

- Novo pitanje: jedan poziv koji vraća strukturirani JSON: `topic` (kratki naziv teme), `title` (kratki naslov), `short_answer` (maks. 2 do 3 rečenice, na hrvatskom), `resources[]` (title, url). Backend povezuje `topic` s postojećom temom korisnika ili stvara novu. Tako pitanja ostaju razvrstana bez dodatne logike.
- Elaboriraj: ZASEBAN poziv (ne dobiva se odmah uz kratki odgovor; cilj je manje tokena). Šalje pitanje i kratki odgovor kao kontekst i sprema novu poruku `kind = long`. Optimizacija tokena je kasniji posao.
- Potpitanje: nova poruka `followup` u istom threadu, s povijesti threada kao kontekstom (ograniči duljinu konteksta).
- Resursi (napomena za Blazor WASM): HTTP provjera URL-a iz preglednika ne radi zbog CORS-a, pa provjera mora ići u Edge Function. Do tada `ResourceMapper` samo odbacuje ne-http(s) adrese, a mock resursi su pretrage na Wikipediji. LLM često izmisli URL-ove. Prije spremanja provjeri da URL postoji (HTTP provjera) ili odbaci neprovjerene, odnosno prikaži kao predloženu pretragu. Ovo riješi prije nego što resursi uđu u UI.

## Izvan MVP-a (kasnije)

- Dnevne zanimljivosti prema interesima
- Generiranje kvizova iz odabranih tema
- Povezivanje novih pitanja s ranijim pitanjima
- Prijava Appleom i e-poštom
- "Donesi svoj API ključ"
- PWA / instalacija na početni zaslon

## Predloženi redoslijed rada

1. Skeleton Blazor WASM projekta i Supabase migracija za gornju shemu. (GOTOVO: `src/Curiosity`, `supabase/migrations/`.)
2. Auth (Google OAuth preko Supabasea) i sesije.
3. `ILlmProvider` + implementacija za odabrani besplatni API preko Supabase Edge Function; novo pitanje (JSON izlaz, razvrstavanje u temu).
4. Servisi: popis threadova, dohvat threada, Elaboriraj, potpitanje, profil (statistika, interesi).
5. Ekrani (Razor komponente), redom: prijava, početna, pitanje, profil.
6. Provjera resursa, rukovanje greškama i limitima LLM-a (besplatna razina ima kvote).

## Pravila rada

- Prije većih odluka (framework za frontend, odabir LLM-a, struktura projekta) kratko predloži opcije i pričekaj odgovor. Korisnik želi sudjelovati u odlukama, ne dobiti sve odjednom.
- Drži MVP malim; ne dodaj značajke iz popisa "Izvan MVP-a".
- Ne spremaj API ključeve u repozitorij; koristi konfiguraciju okoline.
