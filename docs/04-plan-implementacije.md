# Plan implementacije – NNT Bioskop

Čekirati `[x]` kad se stavka završi. Odbrana: 21–25.12.2026 (ili ispitni rok).

## Faza 0 – Model
- [x] Konceptualni model (`docs/01-konceptualni-model.md`)
- [ ] DBML (`docs/bioskop.dbml`) – proveriti u dbdiagram.io

## Faza 1 – Solution, Domain, baza
- [x] `NNTBioskop_Seminarski/NNTBioskop_Seminarski.slnx` (Rider) sa projektima `Domain`, `Infrastructure`, `Application`, `RestWebApi`, `LoadTest` (net10.0)
- [x] `.gitignore` za .NET (bin/obj, user-secrets) + `temp/`
- [x] Entiteti: `Film`, `Zanr`, `Glumac`, `Uloga`, `Sala`, `Sediste`, `Projekcija`, `Karta`, `Korisnik : IdentityUser`
- [x] `BioskopContext : IdentityDbContext<Korisnik>` + konfiguracija u `OnModelCreating` (kao na vežbama) (ključevi, unique indeksi, `decimal(10,2)`, `DeleteBehavior.Restrict`/`Cascade` po SPI tabeli)
- [x] M:N Film–Zanr (skip navigacije), Uloga i Karta preko eksplicitnih entiteta
- [x] Prva migracija `Init` (primenjena na bazu NNTBioskop); [x] seed (`Infrastructure/BioskopSeed.cs`, poziva se iz `Program.cs`) podataka (žanrovi, glumci, ~30 filmova, 3 sale sa sedištima, ~200 projekcija) – deterministički (fiksni Random seed)

## Faza 2 – Pristup podacima
- [x] Odluka: kao na vežbama – handleri rade direktno sa `BioskopContext` (DbContext = UoW, DbSet = Repository); **potvrđeno: arhitektura kao sa vežbi, Repository ne mora**
- ~~`IUnitOfWork` + repozitorijumi~~ – ne radi se (rezerva: Task 24)
- [ ] Registracija u DI (`AddInfrastructure(configuration)` extension)

## Faza 3 – Aplikacioni sloj i API
- [x] DTO-ovi i mapiranje (ručno)
  - [x] Filmovi: `FilmDtos` + `GetRepertoarQuery`, `GetFilmByIdQuery` + `FilmoviController` (`GET na-repertoaru`, `GET {id}`) — Task 7
- [x] Komande/upiti + validatori + handleri (spisak u `docs/02-specifikacija.md` 2.5.2.2)
  - [x] Filmovi: `CreateFilmCommand`, `UpdateFilmCommand`, `DeleteFilmCommand` + `FilmRules` + `POST`, `PUT {id}`, `DELETE {id}` u `FilmoviController` — Task 8
  - [x] Zanrovi, glumci, uloge: `CreateZanrCommand`, `GetZanroviQuery`, `CreateGlumacCommand`, `DodajUloguCommand` + `ZanroviController`, `GlumciController`, `POST api/filmovi/{id}/uloge` — Task 9
  - [x] Sale i projekcije: `CreateSalaCommand`, `CreateProjekcijaCommand`, `GetSlobodnaMestaQuery` + `SaleController` (`POST`), `ProjekcijeController` (`POST`, `GET {id}/slobodna-mesta`) — Task 10
- [x] Validacija ručno u handleru (`ValidateAndThrowAsync`, kao na vežbama)
- [x] Izuzeci `NotFoundException`, `ConflictException` + `GlobalExceptionHandler` → ProblemDetails (400/404/409/500) — `ForbiddenException` nije potreban: 403 daje `[Authorize(Roles = "Admin")]` (Task 11)
- [x] Kontroleri: `FilmoviController` (`GET na-repertoaru`, `GET {id}`, `POST`, `PUT {id}`, `DELETE {id}`), `ZanroviController`, `GlumciController`, `SaleController`, `ProjekcijeController` (`GET {id}/slobodna-mesta`), `KarteController` (`POST`, `GET moje`), `AuthController`
- [x] Statusni kodovi: 200/201 (CreatedAtAction)/204/400/401/403/404/409 — provereno `RestWebApi.http` (72 zahteva, Task 13)

## Faza 4 – Identity + JWT (obrazac Vežbe 10)
- [x] `AddIdentityCore<Korisnik>().AddRoles<IdentityRole>().AddEntityFrameworkStores<BioskopContext>()`
- [x] `IJwtService` / `JwtTokenService` (Infrastructure/Services); JWT sa Issuer/Audience/rokom 60 min, `Jwt:Key` u user-secrets; claim-ovi NameIdentifier, Name, Role
- [x] `RegisterCommand` (→ 201 / 400 sa IdentityResult.Errors), `LoginCommand` (→ token / 401), `AuthController`
- [x] Seed uloga Admin/Korisnik i admin naloga (izdvojen u `IdentitySeeder`)
- [x] `[Authorize(Roles="Admin")]` na izmenama, `[AllowAnonymous]` na GET-ovima (Task 11); `[Authorize]` na `KarteController` (Task 12)

## Faza 5 – Baseline merenje (varijanta A)
- [x] `RepertoarDbHitCounter` + dijagnostički endpointi (bez provere okruženja; koriste se samo za merenje)
- [x] `LoadTest`: 1000 GET sekvencijalno i paralelno, p95, warm-up, izvoz CSV u `docs/rezultati/`
- [x] 3 ponavljanja → tabela T1/T2/T3 (A)

## Faza 6 – Keš
- [x] `Cache:Mode` opcija; `IMemoryCache` u `GetRepertoarQuery` handleru (TTL 60 s) → B
- [x] Test svežine (T3) za B – pokazati zastarelu vrednost
- [x] Invalidacija u `UpdateFilmCommand` (+ ostale komande koje menjaju repertoar) → C
- [x] `HybridCache` (`Microsoft.Extensions.Caching.Hybrid`) → D; stampede test (T4)

## Faza 7 – Ponovljena merenja
- [x] T1–T4 za sve varijante, 3×, Release
- [x] Grafikon (p95 po varijanti, broj odlazaka u bazu) – `docs/rezultati/grafikon-kesiranje.svg` i `.png`

## Faza 8 – Dokumentacija i prezentacija
- [x] Popuniti šablon (ćirilica), poglavlja 1 i 2 iz `01-…` i `02-…` + dijagrami (DER, relacioni, arhitektura, aplikacioni sloj, sloj pristupa podacima – DbContext kao UoW) → `docs/dokumentacija/Projektna_dokumentacija_NNTBioskop.docx` (Task 21)
- [x] Poglavlje 3 iz `03-…` + rezultati (Task 22)
- [x] Veza zahtev → PIM → kod (tabela: ФЗ/НФЗ → komanda/upit → fajl)
- [x] Literatura (navesti korišćene AI alate)
- [x] Prezentacija ~10 min: problem, tok jednog zahteva (Controller → MediatR → Handler (validacija) → keš → EF Core), merenje i rezultat, šta se kešira a šta ne i zašto, jedno ograničenje

## Faza 9 – (opciono) Frontend za prezentaciju
- [ ] Samo ako ostane vremena (ne mora, dozvoljen samo u prezentacione svrhe) – Task 25
