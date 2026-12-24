# NNT Bioskop – kontekst projekta

Projekat za predmet **Napredne .NET tehnologije** (FON, Beograd). Radi se **samostalno**.
Istraživačka tema: **7 – Keširanje: brži GET bez zastarelih podataka**. Domen: **bioskop**.

## Izvori (samo za čitanje)
- `temp/Projekat/NNT_teme.pdf` – zahtevi predmeta i opis teme 7.
- `temp/Projekat/Projektna_dokumentacija_sablon_v2.pdf` – šablon dokumentacije (CIM, PIM, rezultati teme).
- `temp/Vezbe 0X/` – projekti sa vežbi; **najnoviji obrazac je `temp/Vezbe 09/NNT09-11`**. `temp/` se ne menja i ne ide u git.

## Radni dokumenti
- `docs/bioskop.dbml` – model baze (dbdiagram.io).
- `docs/01-konceptualni-model.md` – CIM (ćirilica, gotov tekst za poglavlje 1).
- `docs/02-specifikacija.md` – PIM skelet (rečnik, SPI/VPI, ugovori, CQRS, UoW).
- `docs/03-istrazivacka-tema.md` – dizajn eksperimenta za keširanje + tabele rezultata.
- `docs/04-plan-implementacije.md` – faze i checklista; ažurirati čekiranjem kad se faza završi.
- `docs/05-taskovi.md` – **projekat podeljen na numerisane taskove (Task 1, Task 2, …)**.

## Rad po taskovima
Kad korisnik kaže „radi Task N“: pročitaj `docs/05-taskovi.md`, uradi **samo** taj task po pravilima na vrhu tog fajla (build, provera, čekiranje), pokaži izmenjene fajlove i komit poruku i **komituj tek uz potvrdu korisnika** – jedan task = jedan komit. Taskovi 1–4 su već komitovani kao `Initial commit`.
- **Komit poruke uvek u obliku „Dodao sam …“** (latinicom bez dijakritika), npr. `Dodao sam migraciju Init`, `Dodao sam upite za repertoar i detalje filma`. Bez Co-Authored-By.

## Obavezni zahtevi aplikacije (30 p.)
EF Core Code First + migracije; veza 1:N; M:N sa dodatnim podatkom (Uloga, Karta); Web API sa DTO-ovima, ispravnim statusnim kodovima i FluentValidation; Unit of Work + Repository (**Repository ne mora** – DbContext je UoW, DbSet je Repository); **CQRS sa MediatR**; **ASP.NET Core Identity + JWT**; dokumentacija sa jasnom vezom zahtev → PIM → kod.

## Arhitektura (solution `NNTBioskop_Seminarski/NNTBioskop_Seminarski.slnx` – napravljen u Rideru; svi projekti su u folderu `NNTBioskop_Seminarski/`) – **hibrid kao na Vežbama 09** (slajd 12–14, Vežbe 07)
- **Odluka (decembar 2026):** „Arhitektura kao sa vežbi. Repository ne mora, o tome ćemo pričati sledeće nedelje.“ → handleri rade direktno sa `BioskopContext`-om (DbContext = Unit of Work, DbSet = Repository). Eksplicitni `IUnitOfWork`/repozitorijumi se **ne prave**; ako posle predavanja o Repository-ju odlučimo drugačije, to je Task 24.
- `Domain` – entiteti (Film, Zanr, Glumac, Uloga, Sala, Sediste, Projekcija, Karta, Korisnik : IdentityUser). Bez EF Core paketa (samo `Microsoft.Extensions.Identity.Stores` zbog IdentityUser, kao na vežbama).
- `Application` – CQRS (komande/upiti + handleri), validatori, DTO-ovi, izuzeci, keš i invalidacija. Referencira `Infrastructure` i `Domain` (kao na vežbama).
- `Infrastructure` – `BioskopContext : IdentityDbContext<Korisnik>`, konfiguracije, migracije, seed. Referencira `Domain`.
- `RestWebApi` – kontroleri, `GlobalExceptionHandler` (ProblemDetails), JWT, registracija servisa (Composition Root).
- `LoadTest` – konzolna aplikacija za merenja (1000 GET, p95, stampede).
- Na odbrani znati objasniti: zašto je DbContext Unit of Work (change tracking + jedan `SaveChangesAsync` = jedna transakcija) i DbSet Repository; razlika hibrid vs Onion (gde je interfejs).

## Potvrđene odluke (decembar 2026)
- **Arhitektura:** kao sa vežbi (hibrid). **Repository ne mora** (tema sledećeg predavanja).
- **Konceptualni model i endpointi:** „sasvim je ok“.
- **Odbrana:** treba objasniti **zašto se neki endpointi keširaju, a neki ne** (tabela u `docs/03-istrazivacka-tema.md`).
- **Frontend:** ne mora; dozvoljen je (može i generisan) **samo u prezentacione svrhe** → opcioni Task 25, posle svega obaveznog.

## Šta je rađeno na vežbama (`temp/`: kod + .pptx slajdovi)
- **01** – način polaganja; C# za Java programere: svojstva, nullable, record + `with`, pattern matching, LINQ, delegati, virtual/override/new/sealed, struct vs class, boxing.
- **02** – Action/Func, lambde, closure; Task, Thread Pool, ContinueWith, async/await; `Task.WhenAll`; „async all the way“ (ne `.Result`/`.Wait()`); simulacija servera: blokirajuće vs neblokirajuće čekanje.
- **03–04** – Minimal API: Kestrel → HttpContext → middleware pipeline → rutiranje → endpoint; `MapGet/Post/Put/Delete`, `{id:int}`, binding (ruta/query/telo/`[FromX]`); `Results.Ok/NotFound/Created/Problem/ValidationProblem`; ProblemDetails (RFC 9457), `AddProblemDetails` + `UseStatusCodePages`; middleware kao delegat (`app.Use` sa `Stopwatch` – logovanje trajanja), short-circuit (401), **redosled middleware-a** (ExceptionHandler → HttpsRedirection → … → Authentication → Authorization → endpoint).
- **05 DI** – bez DI → ručni DI → kontejner; Composition Root (`Program.cs`); kontroler sa servisom kroz konstruktor; statusni kodovi (200/201 `CreatedAtAction`/204/404/409); životni vekovi Transient/Scoped/Singleton, **captive dependency** (Singleton ne sme zavisiti od Scoped); DTO (`record`, ručno mapiranje extension metodama); validacija atributima.
- **05 EF Core** – Code First (klase → DbContext → migracija → baza); konvencije (Id = PK IDENTITY, string NOT NULL, `string?` NULL); `ToTable`, `HasPrecision(18,2)`, `HasKey`, `ValueGeneratedNever`; stanja entiteta (Added/Modified/Deleted/Unchanged) i `SaveChangesAsync`; DbContext je Scoped, nikad static/Singleton; 1:N (FK na strani „više“, navigacija; nullable FK i migracija nad postojećim podacima); `AnyAsync`; Include → object cycle → **napolje uvek DTO preko `Select` projekcije**.
- **06** – bioskop (Film 1:N Projekcija, `HasData` seed, Minimal API filtriranje, ručna validacija).
- **07 Arhitektura** – Layered vs **Onion** (interfejs u jezgru, Infrastructure ga implementira) vs Vertical Slice vs Hibrid; **CQRS**: Command menja stanje i vraća minimum (Id ili bool), Query samo čita i vraća DTO projekcijom bez Include; MediatR (`ISender`, jedna poruka = jedan handler); tanak kontroler (HTTP → poruka → `Send` → status), `[FromQuery]` za query objekte, `command with { Id = id }`.
- **07 M:N i EAV** – implicitna spojna tabela (liste sa obe strane), M:N sa podatkom → eksplicitni entitet + `UsingEntity`; rad sa vezom preko liste (Add/Remove uz Include); EAV prednosti/mane.
- **08** – sopstveni izuzetak `NotFoundException` (handler **baca**, ne vraća null/bool), `IExceptionHandler` → `GlobalExceptionHandler` (404 + ProblemDetails, ostalo 500 bez detalja), kontroler bez try/catch; FluentValidation (`AbstractValidator`, `AddValidatorsFromAssemblyContaining`, `ValidateAndThrowAsync` u handleru) → `Results.ValidationProblem(errors, title: "Neispravni podaci")` = 400. Slajd sam navodi kao pojednostavljenje: „validaciju pozivamo ručno u svakom handler-u“ → i mi tako radimo (`ValidationBehavior` je uklonjen da bi kod bio kao na vežbama; nigde nije obavezan).
- **09** (samo kod) – Identity (`IdentityDbContext<Employee>`, `AddIdentityCore().AddRoles<IdentityRole>()`), seed admina i uloga u `Program.cs`, `LoginCommand` vraća JWT (claim-ovi Name + Role), `[Authorize]`.
- **10 Autentifikacija i autorizacija** (`temp/Vezbe 10`: slajdovi + kod `NNT10/NNT07`) – autentifikacija = ko si (neuspeh **401**), autorizacija = šta smeš (neuspeh **403**); `AddIdentityCore` (UserManager/RoleManager, bez cookie-ja; `AddIdentity` + SignInManager nije potreban za JWT); tabele AspNetUsers/AspNetRoles/AspNetUserRoles, sa korisnicima se radi preko `UserManager`/`RoleManager`, ne DbSet; seed uloga i prvog admina (`IdentitySeeder`, podaci iz konfiguracije `AdminUser:Email/Password`), Admin se ne bira pri registraciji; **register**: `CreateAsync` + `AddToRoleAsync("User")` → 201, loša lozinka → 400 sa `IdentityResult.Errors`; **login**: `FindByEmailAsync` + `CheckPasswordAsync`, isti **401** za nepoznat nalog i pogrešnu lozinku, vraća `{ token }`; **JWT** = header.payload.signature (Base64Url, nije šifrovan; izmena payload-a poništava potpis); claim-ovi `NameIdentifier`, `Name`, po jedan `Role` za svaku ulogu; `Jwt:Key`, `Jwt:Issuer`, `Jwt:Audience` iz konfiguracije, `expires` 60 min; `AddJwtBearer` sa `ValidateIssuer/Audience/Lifetime/IssuerSigningKey = true`; pipeline `UseAuthentication` → `UseAuthorization`; `[Authorize]` na kontroleru, `[Authorize(Roles = "Admin")]` na izmenama, `[AllowAnonymous]` na GET-ovima; handleri i validatori se ne menjaju – pravila pristupa su u atributima. **Kod:** pravljenje tokena izdvojeno u servis `IJwtService` / `JwtTokenService` (`Infrastructure/Services`, `AddScoped<IJwtService, JwtTokenService>()`), `LoginCommand` ga dobija kroz konstruktor. `.http`: `# @name loginAdmin` + `@adminToken = {{loginAdmin.response.body.$.token}}`.
- Kolokvijum 2 pokriva MediatR, FluentValidation i **UoW + Repository**; Repository/UoW nisu rađeni u kodu na vežbama 01–10 (samo slajdovi 3 i 13, Vežbe 07). Repository za projekat ne mora, biće reči na sledećem predavanju.
- **Beleške predavača (speaker notes, Vežbe 07):** slajd 5 – „interfejs je u Application, implementacija u Infrastructure, DI kontejner ih spaja u Program.cs; to je Dependency Inversion“; slajd 12 – „naše rešenje je **hibrid**, najčešće u praksi: projekti prate Onion (Domain, Infrastructure, Application, API), a unutar Application kod je po use case-u“. Slajd 13 pominje rešenje **„Vezbe05“ sa folderima `Layered/` (ima IProductRepository/ProductRepository) i `Cqrs/` (hibrid)** – to rešenje NIJE u `temp/` (temp/Vezbe 05 ga nema); ako se nabavi, to je jedini primer repozitorijuma sa vežbi.
- **Nije rađeno na vežbama:** keširanje – uvodimo sami (jasno objasniti na odbrani).
- Uloge u projektu su `Admin` i `Korisnik` (kao u kodu Vežbi 09/10; slajdovi Vežbi 10 koriste `User`).

## Konvencije (preuzete iz vežbi)
- Projekti se zovu kao na vežbama: `Domain`, `Infrastructure`, `Application`, `RestWebApi` (+ konzolni `LoadTest` umesto `Test`).
- Kontroleri: `[Route("api/[controller]")]`, `[ApiController]`, injektuje se `ISender`; npr. `api/filmovi/na-repertoaru`.
- Okruženje je **Arch Linux** → nema LocalDB. SQL Server 2025 već postoji u Docker kontejneru `sqlserver` (image `mcr.microsoft.com/mssql/server:2025-latest`, port 1433, volume `sqlserver_data`, korisnik `sa` – ugrađeni administrator, njega koristi i aplikacija); Docker Desktop mora biti pokrenut. .NET SDK 10.0.1xx i `dotnet-ef` 10.0.14 su instalirani (migracije iz terminala, iz foldera `NNTBioskop_Seminarski/`: `dotnet ef migrations add X --project Infrastructure --startup-project RestWebApi`). Na Arch-u za build RestWebApi treba paket `aspnet-targeting-pack` (inače NETSDK1226)..
- Baza za ovaj projekat: `NNTBioskop` (ne `NNT` – ta je sa vežbi). Connection string: `Server=localhost,1433;Database=NNTBioskop;User Id=sa;Password=...;TrustServerCertificate=True;` – čita se iz konfiguracije (`ConnectionStrings:Bioskop`), **ceo string je u user-secrets** (`~/.microsoft/usersecrets/4cd8f780-a292-4138-b6f3-73a76e43da7d/secrets.json`, već upisan), ne u git-u. `DbContext` se registruje sa `AddDbContext` + opcije (ne hardkodovan `OnConfiguring` kao na vežbama).
- `net10.0`, `ImplicitUsings`, `Nullable` enable; Microsoft paketi **10.0.16** (10.0.14 sa vežbi ima prijavljene ranjivosti); MediatR 15.x, FluentValidation 12.x (+ DependencyInjectionExtensions), EF Core SqlServer, Identity.EntityFrameworkCore, JwtBearer.
- Komanda/upit, validator i handler u **istom fajlu** (obrazac `temp/Vezbe 09/NNT09-11/Application/Products/Commands/CreateProductCommand.cs`).
- Folderi po funkcionalnoj celini: `Application/Filmovi/Commands`, `Application/Filmovi/Queries`, …
- Nazivi u kodu na srpskom latinicom bez dijakritika (`Zanr`, `Sediste`); dokumentacija na **ćirilici**.
- Domenski izuzeci (`NotFoundException`, `ConflictException`) → `GlobalExceptionHandler` mapira na 404/409; `ValidationException` → 400 (`ValidationProblem`); handler baca izuzetak, kontroler nema try/catch.
- Komande vraćaju minimum (Id / ništa), upiti vraćaju DTO `record` preko `Select` projekcije (`AsNoTracking`); entitet nikad ne izlazi iz API-ja.
- Sve async do kraja (`ToListAsync`, `SaveChangesAsync`, `CancellationToken` prosleđivati).
- Handleri injektuju `BioskopContext` direktno (kao `ProductsContext` na Vežbama 09); jedna komanda = jedan `SaveChangesAsync`.
- JWT po Vežbama 10: `Jwt:Issuer` i `Jwt:Audience` u `appsettings.json`, **`Jwt:Key` u user-secrets** (u kodu vežbi je hardkodovan); rok važenja 60 min; pravljenje tokena u `IJwtService` / `JwtTokenService` kao u kodu Vežbi 10.
- Bez frontenda u projektu (nije obavezan); eventualni front samo za prezentaciju (Task 25).

## Tema 7 – ključne tačke
- Endpoint: `GET /filmovi/na-repertoaru` (anonimno), menja se preko `PUT /filmovi/{id}` (Admin).
- Brojač odlazaka u bazu za upit repertoara (statički `Interlocked` brojač + endpoint/log za očitavanje i reset).
- Varijante: A bez keša → B IMemoryCache sa TTL → C B + brisanje ključa pri izmeni → D HybridCache (stampede).
- Pravila merenja: svako merenje **3×**, Release build, isti seed, reset baze/keša pre ponavljanja; tvrdnja „bolje je“ samo uz broj.
- Ne keširati slobodna mesta / karte (menjaju se svakom kupovinom).
- Na odbrani objasniti za **svaki** GET zašto se kešira ili ne – tabela u `docs/03-istrazivacka-tema.md`.
