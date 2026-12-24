# Taskovi – NNT Bioskop

Jedan task = jedna nova sesija = **jedan komit**. Korisnik kaže „radi Task N“.
Solution: `NNTBioskop_Seminarski/NNTBioskop_Seminarski.slnx` (Rider); sve putanje projekata (`Domain/`, `Application/`, …) su relativne na folder `NNTBioskop_Seminarski/`.

**Pravila za svaki task (obavezno):**
1. Pročitaj `CLAUDE.md` i opis taska ovde; pogledaj obrazac sa vežbi koji task navodi (`temp/Vezbe 09/NNT09-11`; za autentifikaciju `temp/Vezbe 10` – slajdovi i kod `NNT10/NNT07`).
2. Radi **samo** taj task – ne pravi ništa iz sledećih taskova.
3. Na kraju: `dotnet build NNTBioskop_Seminarski/NNTBioskop_Seminarski.slnx` bez grešaka i upozorenja + provera iz „Gotovo kad“.
4. Čekiraj task ovde (`[x]`) i odgovarajuću stavku u `04-plan-implementacije.md`.
5. Pokaži korisniku spisak promenjenih fajlova i predloženu komit poruku (uvek u obliku **„Dodao sam …“**, latinicom bez dijakritika, npr. `Dodao sam migraciju Init`); **komituj tek kad potvrdi** (bez push-a, bez Co-Authored-By). U komit idu samo fajlovi tog taska.

Status: `[x]` gotovo i komitovano · `[~]` kod gotov, nije komitovano · `[ ]` nije počelo.

---

## Faza 1 – Solution, domen, baza

### [x] Task 1 – Solution i projekti
- `.gitignore`, `NNTBioskop.slnx`, projekti `Domain`, `Infrastructure`, `Application`, `RestWebApi`, `LoadTest` (net10.0, paketi i reference kao Vežbe 09, Microsoft paketi 10.0.16), `UserSecretsId` u RestWebApi.
- Ostalo: obrisati/izmeniti `RestWebApi/RestWebApi.http` (još gađa `/weatherforecast`).
- Komit: `Solution i projekti (Domain, Infrastructure, Application, RestWebApi, LoadTest)`

### [x] Task 2 – Domenski entiteti
- `Domain/`: Film, Zanr, Glumac, Uloga, Sala, Sediste, Projekcija, Karta, Korisnik : IdentityUser.
- Komit: `Domenski entiteti bioskopa`

### [x] Task 3 – BioskopContext
- `Infrastructure/BioskopContext.cs`: `IdentityDbContext<Korisnik>`, konstruktor sa `DbContextOptions`, `OnModelCreating` (FilmZanr, `UsingEntity<Uloga>`, Karta unique (ProjekcijaId, SedisteId), Restrict/Cascade po SPI tabeli u `02-specifikacija.md`).
- Komit: `BioskopContext sa konfiguracijom veza`

### [x] Task 4 – Početni podaci i registracija baze
- `Infrastructure/BioskopSeed.cs` (Random(42), 30 filmova / 15 na repertoaru, 3 sale, 204 projekcije); `RestWebApi/Program.cs`: `AddDbContext` iz `ConnectionStrings:Bioskop`, `AddIdentityCore<Korisnik>().AddRoles<IdentityRole>()`, seed uloga + admina + podataka.
- Komit: `Pocetni podaci i registracija baze i Identity-ja`

> Taskovi 1–4 su komitovani zajedno kao `Initial commit` (1aca2bb), na zahtev korisnika. Komit poruke ispod se više ne koriste.

### [x] Task 5 – Migracija Init i provera baze
- **Preduslovi (radi korisnik):** ~~`aspnet-targeting-pack`~~ (instaliran); Docker Desktop + `docker start sqlserver`; Connection string (`User Id=sa`) je već u user-secrets.
- Ako konekcija ne radi: proveriti `dotnet user-secrets list --project RestWebApi` i da kontejner `sqlserver` radi (`docker ps`).
- iz foldera `NNTBioskop_Seminarski/`: `dotnet ef migrations add Init --project Infrastructure --startup-project RestWebApi`, pa `dotnet ef database update ...`.
- Pokrenuti API jednom → seed upisan. Proveriti upitom (`docker exec sqlserver /opt/mssql-tools18/bin/sqlcmd ...` ili kroz EF) broj redova: 30 Film, 16 Zanr, 204 Projekcija, 3 Sala, admin u AspNetUsers.
- Gotovo kad: tabele postoje, podaci tačni, API startuje bez greške.
- Komit: `Dodao sam migraciju Init`

## Faza 2 – Zajednička infrastruktura aplikacije

### [x] Task 6 – Izuzeci, GlobalExceptionHandler, MediatR i FluentValidation
- `Application/Exceptions/`: `NotFoundException`, `ConflictException` (obrazac `CategoryNotFoundException`).
- Validacija kao na vežbama: handler dobija `IValidator<…>` i poziva `ValidateAndThrowAsync` (`ValidationBehavior` je kasnije uklonjen).
- `RestWebApi/ErrorHandling/GlobalExceptionHandler.cs`: ValidationException → 400 `ValidationProblem` (title „Neispravni podaci“), NotFound → 404, Conflict → 409, ostalo → 500 bez detalja; `AddProblemDetails`, `UseExceptionHandler`, `UseStatusCodePages`.
- `Program.cs`: `AddMediatR`, `AddValidatorsFromAssemblyContaining`.
- Gotovo kad: build prolazi; API startuje.
- Komit: `Dodao sam GlobalExceptionHandler, izuzetke i ValidationBehavior`


## Faza 3 – Funkcionalnosti (CQRS + kontroleri)

Svaka komanda/upit + validator + handler u **istom fajlu**; upiti `AsNoTracking` + `Select` u DTO `record`; komande vraćaju Id ili ništa; handler baca izuzetak; kontroler tanak (`ISender`), bez try/catch. Autorizacija se dodaje u Tasku 11.

### [x] Task 7 – Filmovi: upiti
- `Application/Filmovi/FilmDtos.cs`; `Queries/GetRepertoarQuery.cs` (filmovi `NaRepertoaru`, žanrovi, glavni glumci, projekcije u narednih 7 dana) i `Queries/GetFilmByIdQuery.cs` (404 ako ne postoji).
- `RestWebApi/Controllers/FilmoviController.cs`: `GET api/filmovi/na-repertoaru`, `GET api/filmovi/{id}`.
- Gotovo kad: oba GET-a vraćaju 200 sa podacima iz seed-a; nepostojeći id → 404 ProblemDetails.
- Komit: `Dodao sam upite za repertoar i detalje filma`

### [x] Task 8 – Filmovi: komande
- `CreateFilmCommand` (201 `CreatedAtAction`), `UpdateFilmCommand` (204; postavlja `DatumIzmene`; žanrovi), `DeleteFilmCommand` (204; 409 ako ima projekcija).
- Validatori po domenima iz `02-specifikacija.md` (DNazivFilma, DTrajanje 1..600, DStarosnaGranica {0,7,12,14,16,18}, bar jedan postojeći žanr).
- Gotovo kad: POST/PUT/DELETE rade, neispravni podaci → 400, nepostojeći → 404, film sa projekcijama → 409.
- Komit: `Dodao sam kreiranje, izmenu i brisanje filma`

### [x] Task 9 – Žanrovi, glumci i uloge
- `CreateZanrCommand` (409 za duplikat naziva), `GetZanroviQuery`, `CreateGlumacCommand`, `DodajUloguCommand` (M:N sa podatkom; 404 film/glumac, 409 ako uloga postoji).
- Kontroleri `ZanroviController`, `GlumciController` (+ `POST api/filmovi/{id}/uloge`).
- Komit: `Dodao sam zanrove, glumce i uloge`

### [x] Task 10 – Sale i projekcije
- `CreateSalaCommand` (naziv, broj redova, sedišta po redu → generiše sedišta), `CreateProjekcijaCommand` (film i sala postoje; nema preklapanja u sali po trajanju filma → 409), `GetSlobodnaMestaQuery` (**namerno bez keša**).
- Kontroleri `SaleController`, `ProjekcijeController` (`GET api/projekcije/{id}/slobodna-mesta`).
- Komit: `Dodao sam sale, projekcije i slobodna mesta`

### [x] Task 11 – Identity i JWT (obrazac: Vežbe 10 – slajdovi + `temp/Vezbe 10/NNT10/NNT07`)
- **Preduslov (radi korisnik):** `dotnet user-secrets set "Jwt:Key" "<nasumičan string od bar 32 znaka>" --project RestWebApi` (ili ga napravi Claude u `secrets.json`, kao connection string). `Jwt:Issuer` i `Jwt:Audience` idu u `appsettings.json`.
- `Infrastructure/Services/IJwtService.cs` + `JwtTokenService.cs` (kao Vežbe 10): claim-ovi `NameIdentifier` (Id), `Name`, po jedan `Role` za svaku ulogu; `issuer`, `audience`, `expires` = 60 min; ključ iz `IConfiguration`. Registracija `AddScoped<IJwtService, JwtTokenService>()`.
- `Application/Auth/Commands/RegisterCommand.cs` (+ validator: ime, prezime, korisničko ime, email, lozinka): `CreateAsync` + `AddToRoleAsync("Korisnik")`; neuspeh → 400 sa `IdentityResult.Errors`; vraća Id → 201.
- `Application/Auth/Commands/LoginCommand.cs`: `FindByNameAsync` + `CheckPasswordAsync`, `GetRolesAsync`, vraća token; isti **401** za nepoznat nalog i pogrešnu lozinku (`AuthException` → 401 u `GlobalExceptionHandler`).
- `AuthController`: `POST api/auth/register`, `POST api/auth/login` → `{ token }`.
- `Program.cs`: `AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer(...)` sa `ValidateIssuer/Audience/Lifetime/IssuerSigningKey = true`; `UseAuthentication` pre `UseAuthorization`. Seed uloga/admina može da se izdvoji u `IdentitySeeder` (kao slajd 6).
- `[Authorize(Roles = "Admin")]` na izmenama (filmovi, žanrovi, glumci, sale, projekcije); `[AllowAnonymous]` na GET-ovima (repertoar, film, žanrovi, slobodna mesta).
- Gotovo kad: register → 201 (loša lozinka → 400); login → token (pogrešna lozinka → 401); izmena bez tokena → 401, sa tokenom Korisnika → 403, sa admin tokenom → radi; GET bez tokena → 200.
- Komit: `Dodao sam Identity i JWT autentifikaciju`

### [x] Task 12 – Kupovina karte
- `KupiKartuCommand` (korisnik iz claim-a; projekcija postoji i nije počela; sedište pripada sali; zauzeto → 409, uključujući `DbUpdateException` na unique indeksu), `GetMojeKarteQuery`.
- `KarteController`: `POST api/karte` (`[Authorize]`), `GET api/karte/moje`.
- Komit: `Dodao sam kupovinu karte i pregled mojih karata`

### [x] Task 13 – Ručna provera API-ja
- `RestWebApi/RestWebApi.http` sa svim zahtevima, pokriveni 200/201/204/400/401/403/404/409. Token kao na Vežbama 10: `# @name loginAdmin` + `@adminToken = {{loginAdmin.response.body.$.token}}` (isto za običnog korisnika).
- Gotovo kad: svaki zahtev daje očekivani status (zapisati u odgovoru korisniku).
- Komit: `Dodao sam HTTP zahteve za proveru API-ja`

## Faza 4 – Istraživačka tema (keširanje) – vidi `03-istrazivacka-tema.md`

### [x] Task 14 – Brojač odlazaka u bazu
- `Application/Common/RepertoarDbHitCounter.cs` (statički `Interlocked`), uvećava se u `GetRepertoarQuery` handleru tačno pre upita bazi; `DijagnostikaController`: `GET api/dijagnostika/db-hits`, `POST api/dijagnostika/reset` (bez provere okruženja).
- Komit: `Dodao sam brojac odlazaka u bazu za repertoar`

### [x] Task 15 – LoadTest aplikacija
- `LoadTest/`: argumenti (bazni URL, broj zahteva, paralelizam, scenario `opterecenje | svezina | stampede`), 50 zahteva zagrevanja, Stopwatch po zahtevu → prosek, p50, p95, max, req/s, očitavanje brojača; izvoz CSV u `docs/rezultati/`.
- Scenario svežina: GET → PUT (admin token) → GET, 10 puta, broj zastarelih odgovora. Stampede: 20 istovremenih (`Task.WhenAll` + zajednički start).
- Komit: `Dodao sam LoadTest za opterecenje, svezinu i stampede`

### [x] Task 16 – Merenje varijante A (bez keša)
- Release, restart API-ja + reset brojača pre svakog ponavljanja, 3×; popuniti T1/T2/T3 za A u `03-istrazivacka-tema.md`.
- Komit: samo ako se menja kod/skripte (rezultati su u `docs/`, koji je u `.gitignore`).

### [x] Task 17 – Varijanta B: IMemoryCache sa TTL
- Opcija `Cache:Mode` (`None | Memory | MemoryInvalidate | Hybrid`) u `appsettings.json`; `Application/Common/CacheKeys.cs`; `IMemoryCache.GetOrCreateAsync` u `GetRepertoarQuery` sa apsolutnim TTL 60 s.
- Izmeriti B (T1/T2) i svežinu (T3) – očekuje se zastarela vrednost.
- Komit: `Dodao sam kesiranje repertoara preko IMemoryCache sa TTL`

### [x] Task 18 – Varijanta C: invalidacija
- Kod `MemoryInvalidate`: `Remove(CacheKeys.Repertoar)` posle uspešnog `SaveChangesAsync` u svim komandama koje menjaju repertoar (Create/Update/Delete film, projekcija, uloga, žanrovi filma).
- Izmeriti C (T1/T2/T3).
- Komit: `Dodao sam brisanje kesa repertoara pri izmeni`

### [x] Task 19 – Varijanta D: HybridCache i stampede
- Paket `Microsoft.Extensions.Caching.Hybrid`; `GetOrCreateAsync` + `RemoveAsync` u komandama; stampede test (T4) za B i D (po potrebi privremeni `Task.Delay(200)` u fabrici).
- Komit: `Dodao sam HybridCache i zastitu od stampede-a`

### [x] Task 20 – Konačna merenja i grafikon
- Sve varijante 3×, popuniti T1–T4; grafikon p95 i broja odlazaka u bazu po varijanti.

## Faza 5 – Dokumentacija i odbrana

### [x] Task 21 – Dokumentacija: poglavlja 1 i 2 (ćirilica, po šablonu)
- Iz `01-…` i `02-…`; dijagrami (konceptualni, relacioni, arhitektura, aplikacioni sloj); arhitektura = hibrid sa vežbi, a pristup podacima = `BioskopContext` kao Unit of Work i `DbSet` kao Repository (Repository ne mora).

### [x] Task 22 – Dokumentacija: poglavlje 3 i veza zahtev → kod
- Rezultati T1–T4, tumačenje, ograničenja; **tabela „koji endpoint se kešira i zašto“** iz `03-istrazivacka-tema.md` (objasniti na odbrani); tabela ФЗ/НФЗ → komanda/upit → fajl; literatura (navesti AI alate).

### [x] Task 23 – Prezentacija (~10 min)
- Problem, tok jednog zahteva (Controller → MediatR → Handler (validacija) → keš → EF Core), merenja, **slajd „šta keširam, a šta ne i zašto“**, jedno ograničenje.
- Za prikaz se koristi `.http` fajl / Scalar/OpenAPI (frontend nije obavezan – vidi Task 25).

### [ ] Task 24 – (NE RADI SE – Repository ne mora) Unit of Work i Repository
- Ostaje samo kao rezerva ako se posle predavanja o Repository-ju odluči drugačije: `IUnitOfWork` + repozitorijumi (interfejsi u `Application`, implementacija u `Infrastructure`), handleri prelaze sa `BioskopContext` na `IUnitOfWork`.

### [ ] Task 25 – (opciono, poslednje) Jednostavan frontend samo za prezentaciju
- Front ne mora; dozvoljen (može i generisan) **samo u prezentacione svrhe**. Raditi tek kad su Taskovi 1–23 gotovi.
- Predlog: jedna statička stranica (npr. `RestWebApi/wwwroot/index.html` + fetch) – repertoar, login, izmena filma, prikaz da li je odgovor stigao iz keša (broj odlazaka u bazu). Ne uvoditi novi framework.
- Komit: `Dodao sam jednostavan frontend za prezentaciju`
