# Task 12 – Kupovina karte

Komit poruka: `Dodao sam kupovinu karte i pregled mojih karata`

## Novi fajlovi
- `Application/Karte/KartaDtos.cs` – `KartaDto(Id, Film, Sala, Red, Broj, Pocetak, Cena, DatumKupovine)`.
- `Application/Karte/Commands/KupiKartuCommand.cs` – komanda (`ProjekcijaId`, `SedisteId`, `KorisnikId`), validator i handler u istom fajlu; vraća Id karte.
  - Validator: `ProjekcijaId > 0`, `SedisteId > 0`, `KorisnikId` nije prazan (400).
  - Handler redom: projekcija postoji (404) → nije počela (409) → sedište postoji u sali projekcije (404) → sedište nije zauzeto (409) → `Add` + jedan `SaveChangesAsync`.
  - Cena se kopira iz `Projekcija.CenaKarte`, `DatumKupovine = DateTime.Now` (isto vreme kao `Pocetak` i `DatumIzmene` u ostatku projekta).
  - `DbUpdateException` čiji je `InnerException` `SqlException` broj 2601/2627 (povreda unique indeksa `(ProjekcijaId, SedisteId)`) → `ConflictException` (409).
- `Application/Karte/Queries/GetMojeKarteQuery.cs` – `AsNoTracking` + `Select` u `KartaDto`, bez `Include` (EF pravi JOIN-ove iz navigacija u projekciji); sortirano po početku projekcije, pa redu i broju.
- `RestWebApi/Controllers/KarteController.cs` – `[Authorize]` na kontroleru (svaka prijavljena uloga):
  - `POST api/karte` → 201 `{ id }` (kao `AuthController.Register`, jer ne postoji `GET api/karte/{id}` za `CreatedAtAction`).
  - `GET api/karte/moje` → 200, lista `KartaDto`.
  - Id korisnika iz claim-a `ClaimTypes.NameIdentifier`: `command.KorisnikId = User.FindFirstValue(...)` – isti obrazac kao `command.Id = id`.

## Izmenjeni fajlovi
- Nijedan postojeći fajl u kodu. (`docs/04-plan-implementacije.md` i `docs/05-taskovi.md` čekirani, ali su u `.gitignore`.)

## Provera (sve prošlo)
Build: 0 upozorenja, 0 grešaka. API pokrenut sa `--launch-profile http`, registrovana dva test korisnika (uloga Korisnik).

| # | Zahtev | Očekivano | Dobijeno |
|---|--------|-----------|----------|
| 1 | POST api/karte bez tokena | 401 | 401 |
| 2 | Korisnik1 kupuje projekcija 50 / sedište 1 | 201 | 201 `{id:1}` |
| 3 | Korisnik2 isto sedište | 409 | 409 „Sediste je vec zauzeto…“ |
| 4 | Nepostojeća projekcija 999999 | 404 | 404 |
| 5 | Sedište 121 (Sala 2) za projekciju u Sali 1 | 404 | 404 |
| 6 | Projekcija 1 (počela 12.12.) | 409 | 409 „Projekcija je vec pocela…“ |
| 7 | `projekcijaId: 0, sedisteId: -1` | 400 | 400 ValidationProblem |
| 8 | Korisnik2 šalje `korisnikId: "lazni"` u telu | karta na Korisnika2 | 201, karta je na Korisniku2 (proveren u bazi) |
| 10/11 | GET api/karte/moje za K1 i K2 | samo svoje | K1 vidi 1 kartu, K2 svoje 2 |
| 12 | GET api/karte/moje bez tokena | 401 | 401 |
| 13 | GET slobodna-mesta projekcije 50 | bez kupljenih | 117 slobodnih (120 − 3), kupljena sedišta nisu u listi |
| 14 | 5 paralelnih curl-ova na isto sedište | 1×201, 4×409 | 1×201, 4×409 |
| 15 | 20 sedišta × 5 paralelnih zahteva | 1×201 + 4×409 po sedištu | svih 20: 1×201 + 4×409; nijedan 500 |

- Cena karte u bazi = `CenaKarte` projekcije (450.00).
- Kod testa 14 sve odbijene zahteve je uhvatila provera `AnyAsync` (u logu nije bilo „duplicate key“), pa je trka ponovljena na 20 sedišta: tada je u logu bilo 154 linije sa „duplicate key“ (EF Core loguje neuspeli `SaveChanges` na nivou Error), a svi takvi zahtevi su ipak vratili 409 – dakle `catch` radi.
- Seed ima 39 projekcija koje su već počele (seed je upisan 11.12., projekcije kreću od sutradan), pa je pravilo „projekcija nije počela“ provereno direktno, bez izmene podataka.
- Posle testova obrisane karte, `AspNetUserRoles` i `AspNetUsers` test korisnika (`t12korisnik1`, `t12korisnik2`, `t12trka`): Karta 0, AspNetUsers 1 (admin), Film 30, Projekcija 204, Sediste 248. IDENTITY brojač tabele `Karta` nije resetovan (sledeća karta neće imati Id 1) – ne utiče na rad.
- Napomena: SQL Server u kontejneru radi u UTC-u (`GETDATE()` je sat manje od lokalnog), a aplikacija upoređuje sa `DateTime.Now` (lokalno) – poređenje se radi u aplikaciji, pa je dosledno sa načinom na koji seed upisuje `Pocetak`.

## Odluke (obrazloženje)
1. **Projekcija je počela → 409 Conflict**, ne 400. Zahtev je sintaksno i sadržinski ispravan (projekcija i sedište postoje); odbija se zbog **trenutnog stanja resursa** na serveru – isti zahtev bi pre početka projekcije prošao. 400 je za neispravan zahtev sam po sebi (to pokriva validator). Zato ovo pravilo nije u validatoru, nego u handleru (zahteva čitanje baze).
2. **Sedište ne postoji ili je iz druge sale → 404 Not Found**, jednim upitom `Id == SedisteId && SalaId == salaProjekcije`. Sedište se posmatra kao deo sale projekcije: za tu projekciju traženo sedište ne postoji. Jedan upit umesto dva, ista `NotFoundException` kao za projekciju. Mana: klijent ne razlikuje „sedište ne postoji uopšte“ od „sedište je u drugoj sali“ (poruka kaže „Sediste u sali projekcije sa id X ne postoji“). Alternativa bi bila 400 (neispravna kombinacija ulaza).
3. **Dupla zaštita od duple prodaje:** prvo `AnyAsync` (brz, jasan 409 u običnom slučaju), a zatim unique indeks u bazi kao konačna garancija – između provere i `SaveChangesAsync` drugi zahtev može da upiše istu kartu (check-then-act trka). Prepoznaje se samo povreda unique indeksa (SQL greške 2601/2627); ostale greške baze idu dalje kao 500.
4. **Korisnik iz claim-a, ne iz tela:** kontroler upisuje `KorisnikId` posle model binding-a, pa vrednost iz tela (ako je neko pošalje) biva prepisana. Handler ne zna za HTTP/`User` – dobija samo podatak, kao `Id` iz rute. Validator `NotEmpty` je dodatna zaštita (sa `[Authorize]` claim uvek postoji).
5. **Cena iz projekcije**, ne iz zahteva – klijent ne sme da bira cenu; karta čuva svoju kopiju cene (kasnija promena cene projekcije ne menja prodate karte).
6. **201 bez `Location`** – nema endpointa za jednu kartu; telo `{ id }` kao kod registracije.
7. **Bez keša** – karte i slobodna mesta se menjaju svakom kupovinom; `GET api/karte/moje` je personalizovan (ključ po korisniku, mala stopa pogotka) i tiče se novca (tabela u `docs/03-istrazivacka-tema.md`).

## Beleške za odbranu
- **Tok zahteva:** `POST api/karte` → JwtBearer autentifikacija (401 ako nema tokena) → `[Authorize]` → kontroler dopisuje `KorisnikId` iz claim-a → `ISender.Send` → `ValidationBehavior` (400) → handler (404/409) → `SaveChangesAsync` → 201.
- **Zašto `AnyAsync` nije dovoljan:** dva zahteva istovremeno pročitaju „slobodno“ i oba pokušaju upis; baza je jedino mesto koje vidi oba upisa, pa unique indeks `(ProjekcijaId, SedisteId)` propušta samo prvi. Test: 20 × 5 paralelnih zahteva → uvek tačno jedna karta.
- **Zašto `catch ... when`:** filter izuzetka hvata samo povredu jedinstvenosti; ostale `DbUpdateException` (npr. FK) se ne pretvaraju u 409 i završe kao 500 u `GlobalExceptionHandler`-u.
- **Jedna komanda = jedan `SaveChangesAsync`:** provere su samo čitanja (`AsNoTracking`/`AnyAsync`), jedino upisivanje je `Karte.Add` – jedna transakcija (DbContext = Unit of Work).
- **409 vs 400 vs 404:** 400 = loš zahtev (validator); 404 = traženi resurs ne postoji (projekcija, sedište u toj sali); 409 = zahtev je ispravan, ali je u sukobu sa stanjem (sedište zauzeto, projekcija počela).
- **`GET api/karte/moje` bez parametra korisnika:** korisnik nikad ne šalje svoj Id, pa ne može da traži tuđe karte (nema IDOR-a); provereno sa dva korisnika.
- **Upit bez `Include`:** `Select` projekcija preko navigacija (`k.Projekcija.Film.Naziv`, `k.Sediste.Red`) → EF generiše JOIN i čita samo potrebne kolone; entitet ne izlazi iz API-ja.
