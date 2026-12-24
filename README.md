# 🎬 NNT Bioskop

REST API za bioskop: repertoar, projekcije, slobodna mesta i kupovina karata.

Seminarski rad iz predmeta **Napredne .NET tehnologije** (FON, Univerzitet u Beogradu). Istraživačka tema je **keširanje: brži GET bez zastarelih podataka**. Isti endpoint je izmeren u četiri varijante, od čitanja direktno iz baze do `HybridCache`-a.

**Tehnologije:** .NET 10 · ASP.NET Core Web API · EF Core 10 · SQL Server · MediatR · FluentValidation · ASP.NET Core Identity + JWT

## Rezultati keširanja

Meren je `GET /api/filmovi/na-repertoaru`.

| Varijanta | p95, sekvencijalno | p95, 10 paralelnih | Stara vrednost posle izmene | Odlazaka u bazu za 20 istovremenih zahteva na prazan keš |
|---|---:|---:|---:|---:|
| **A** – bez keša | 14,19 ms | 24,93 ms | 0 od 10 | 20 |
| **B** – `IMemoryCache`, istek 60 s | 0,88 ms | 1,57 ms | **10 od 10** | 20 |
| **C** – B + brisanje ključa pri izmeni | 0,85 ms | 1,76 ms | 0 od 10 | 20 |
| **D** – `HybridCache` + brisanje ključa | 1,39 ms | 3,18 ms | 0 od 10 | **1** |

![Poređenje varijanti A–D](docs/rezultati/grafikon-kesiranje.png)

- **Keš** smanjuje p95 oko 16 puta u sekvencijalnom testu (A prema B i C).
- **Samo vreme isteka nije dovoljno:** varijanta B posle izmene vraća stari podatak dok ključ ne istekne.
- **Varijanta C** je najbolji izbor za jednu instancu aplikacije: brza je kao B, a podaci su uvek sveži.
- **Varijanta D** jedina štiti bazu kada mnogo zahteva istovremeno naiđe na prazan keš (*cache stampede*), ali je pri punom kešu nešto sporija od B i C.

Vrednosti su prosek 3 ponavljanja po 1000 zahteva, u Release konfiguraciji, sa API-jem i bazom na istom računaru. Metodologija, sva ponavljanja i ograničenja su u [opisu istraživačke teme](docs/03-istrazivacka-tema.md).

Slobodna mesta i karte se namerno **ne** keširaju: menjaju se svakom kupovinom i moraju biti tačni.

## Arhitektura

```mermaid
flowchart LR
    API[RestWebApi] --> APP[Application]
    API --> INF[Infrastructure]
    APP --> INF
    APP --> DOM[Domain]
    INF --> DOM
    INF --> DB[(SQL Server)]
    LT[LoadTest] -. HTTP .-> API
```

| Projekat | Sadržaj |
|---|---|
| `Domain` | Entiteti: film, žanr, glumac, uloga, sala, sedište, projekcija, karta, korisnik |
| `Application` | CQRS komande i upiti, validatori, DTO-ovi, keširanje i brisanje keša |
| `Infrastructure` | `BioskopContext`, migracije, početni podaci, izdavanje JWT-a |
| `RestWebApi` | Kontroleri, obrada grešaka (ProblemDetails), autentifikacija |
| `LoadTest` | Konzolna aplikacija za merenja |

Kontroler šalje komandu ili upit preko MediatR-a, a handler radi direktno sa `BioskopContext`-om. Dvostruku prodaju istog sedišta sprečava jedinstveni indeks nad projekcijom i sedištem.

<details>
<summary>Relacioni model</summary>

![Relacioni model](docs/dokumentacija/slike/relacioni.png)

</details>

## Pokretanje

Potrebni su [.NET 10 SDK](https://dotnet.microsoft.com/download), [Docker](https://www.docker.com/) (ili postojeći SQL Server) i alat `dotnet-ef`:

```bash
dotnet tool install --global dotnet-ef
```

**1. SQL Server**

```bash
docker run -d --name sqlserver -p 1433:1433 \
  -e ACCEPT_EULA=Y -e 'MSSQL_SA_PASSWORD=<lozinka>' \
  mcr.microsoft.com/mssql/server:2025-latest
```

Lozinka mora imati bar 8 znakova i kombinovati velika i mala slova, cifre ili simbole.

**2. Tajne**

Connection string i JWT ključ se čuvaju u user-secrets, van repozitorijuma. Ove i sve naredne komande pokreću se iz foldera `NNTBioskop_Seminarski`.

```bash
cd NNTBioskop_Seminarski
dotnet user-secrets set "ConnectionStrings:Bioskop" "Server=localhost,1433;Database=NNTBioskop;User Id=sa;Password=<lozinka>;TrustServerCertificate=True;" --project RestWebApi
dotnet user-secrets set "Jwt:Key" "<nasumičan string od bar 32 znaka>" --project RestWebApi
```

**3. Baza**

```bash
dotnet ef database update --project Infrastructure --startup-project RestWebApi
```

**4. API**

```bash
dotnet run --project RestWebApi --launch-profile C-invalidate
```

API radi na `http://localhost:5226`, a OpenAPI opis je na `/openapi/v1.json`. Pri prvom pokretanju se upisuju početni podaci i probni administrator `admin` / `admin123`, namenjen samo lokalnom radu.

Gotovi zahtevi za sve endpointe su u [RestWebApi.http](NNTBioskop_Seminarski/RestWebApi/RestWebApi.http).

## Endpointi

| Metoda | Putanja | Pristup | Opis |
|---|---|---|---|
| POST | `/api/auth/register` | svi | Registracija |
| POST | `/api/auth/login` | svi | Prijava, vraća JWT |
| GET | `/api/filmovi/na-repertoaru` | svi | Repertoar (**kešira se**) |
| GET | `/api/filmovi/{id}` | svi | Detalji filma |
| POST | `/api/filmovi` | Admin | Novi film |
| PUT | `/api/filmovi/{id}` | Admin | Izmena filma |
| DELETE | `/api/filmovi/{id}` | Admin | Brisanje filma |
| POST | `/api/filmovi/{id}/uloge` | Admin | Dodavanje uloge glumca u filmu |
| GET | `/api/zanrovi` | svi | Lista žanrova |
| POST | `/api/zanrovi` | Admin | Novi žanr |
| POST | `/api/glumci` | Admin | Novi glumac |
| POST | `/api/sale` | Admin | Nova sala sa sedištima |
| POST | `/api/projekcije` | Admin | Nova projekcija |
| GET | `/api/projekcije/{id}/slobodna-mesta` | svi | Slobodna mesta |
| POST | `/api/karte` | prijavljeni | Kupovina karte |
| GET | `/api/karte/moje` | prijavljeni | Karte prijavljenog korisnika |

Za merenja postoje i `GET /api/dijagnostika/db-hits` i `POST /api/dijagnostika/reset`, koji čitaju i resetuju brojač odlazaka u bazu.

## Ponavljanje merenja

Varijanta se bira profilom pri pokretanju, bez izmene koda:

| Varijanta | Profil | `Cache:Mode` |
|---|---|---|
| A | `A-bez-kesa` | `None` |
| B | `B-memory` | `Memory` |
| C | `C-invalidate` | `MemoryInvalidate` |
| D | `D-hybrid` | `Hybrid` |

```bash
# prvi terminal: API u izabranoj varijanti
dotnet run -c Release --project RestWebApi --launch-profile D-hybrid

# drugi terminal: jedan od scenarija
dotnet run -c Release --no-launch-profile --project LoadTest -- opterecenje 1       # 1000 GET, sekvencijalno
dotnet run -c Release --no-launch-profile --project LoadTest -- opterecenje 10      # 1000 GET, 10 paralelnih
dotnet run -c Release --no-launch-profile --project LoadTest -- svezina admin123    # izmena filma, pa odmah GET
dotnet run -c Release --no-launch-profile --project LoadTest -- stampede            # 20 istovremenih na prazan keš
```

Pre svakog merenja ponovo pokrenite API da bi keš bio prazan.

## Dokumentacija

- [Konceptualni model](docs/01-konceptualni-model.md)
- [Specifikacija](docs/02-specifikacija.md)
- [Istraživačka tema i rezultati](docs/03-istrazivacka-tema.md)
- [Projektna dokumentacija (.docx)](docs/dokumentacija/Projektna_dokumentacija_NNTBioskop_v2.docx)
- [Prezentacija (.pptx)](<docs/dokumentacija/Prezentacija Kesiranje.pptx>)
