# Keširanje repertoara – varijante A, B, C, D i kako se pokreću

Endpoint: `GET /api/filmovi/na-repertoaru` (anoniman). Varijanta se bira jednom promenljivom: `Cache__Mode` (`Cache:Mode` u konfiguraciji). Kod je isti za sve varijante, menja se samo mod.

## 1. Razlike

| | A | B | C | D |
|---|---|---|---|---|
| `Cache__Mode` | `None` (podrazumevano) | `Memory` | `MemoryInvalidate` | `Hybrid` |
| Naziv | bez keša | `IMemoryCache` + TTL | B + brisanje ključa pri izmeni | `HybridCache` + brisanje ključa |
| Čitanje | svaki GET ide u bazu | prvi GET u bazu, ostali iz keša 60 s | isto kao B | isto kao B, ali preko `HybridCache.GetOrCreateAsync` |
| Izmena (PUT/POST/DELETE) | nema šta da se briše | keš se ne dira → **zastareo do 60 s** | `cache.Remove("repertoar")` posle `SaveChangesAsync` | `hybridCache.RemoveAsync("repertoar")` posle `SaveChangesAsync` |
| Svežina posle PUT | uvek sveže | **staro** (10 od 10 puta) | sveže (0 od 10 staro) | sveže (0 od 10 staro) |
| Stampede (20 istovremenih na prazan keš) | – (nije mereno) | **20** odlazaka u bazu | isto kao B (nije mereno) | **1** odlazak u bazu |
| Brzina kad je keš pun | najsporije (p95 ≈ 14,6 ms, T1) | najbrže (p95 ≈ 0,90) | najbrže (p95 ≈ 0,78) | sporije od B/C (p95 ≈ 2,50), ali brže od A |

Šta svako rešava, a šta ne:
- **A** – uvek tačno, ali svaki zahtev košta upit (spor, opterećuje bazu).
- **B** – brzo, ali posle izmene korisnici vide staru vrednost do isteka TTL-a.
- **C** – brzo i sveže; ne štiti od stampede-a (kad keš ostane prazan, svi istovremeni zahtevi idu u bazu).
- **D** – sveže i štiti bazu od stampede-a (jedan upit za sve koji čekaju). Cena: u stabilnom stanju sporiji od `IMemoryCache`, verovatno zbog deserijalizacije `List<…>` iz L1 pri svakom čitanju (hipoteza, nije mereno).

Gde je šta u kodu (`NNTBioskop_Seminarski/`):
- `Application/Common/CacheOptions.cs` – enum `CacheMode` (None, Memory, MemoryInvalidate, Hybrid) i `CacheOptions`.
- `Application/Common/CacheKeys.cs` – ključ `repertoar`.
- `Application/Filmovi/Queries/GetRepertoarQuery.cs` – bira keš po modu; `UcitajIzBaze` povećava brojač odlazaka u bazu (`RepertoarDbHitCounter`).
- Komande koje brišu keš (samo u modu C/D): `CreateFilm`, `UpdateFilm`, `DeleteFilm`, `DodajUlogu`, `CreateProjekcija`.
- `RestWebApi/Program.cs` – `AddMemoryCache()`, `AddHybridCache()`, `Configure<CacheOptions>`.
- `LoadTest/Program.cs` – merenja.

TTL je u svim kešovanim varijantama 60 s. Ne keširaju se slobodna mesta ni karte (menjaju se svakom kupovinom).

## 2. Kako se pokreće

Preduslovi: Docker Desktop radi, kontejner `sqlserver` je pokrenut (`docker start sqlserver`), connection string i `Jwt:Key` su u user-secrets. Svi koraci iz foldera `NNTBioskop_Seminarski/`.

### Build (Release)
```bash
dotnet build RestWebApi -c Release
dotnet build LoadTest -c Release
```

### Pokretanje API-ja u željenom modu
Iz foldera `RestWebApi/` (zbog `appsettings.json`), zameni `<mod>` sa `None`, `Memory`, `MemoryInvalidate` ili `Hybrid`:
```bash
cd RestWebApi
Cache__Mode=<mod> ASPNETCORE_ENVIRONMENT=Development ASPNETCORE_URLS=http://localhost:5226 dotnet bin/Release/net10.0/RestWebApi.dll
```
`Development` je potreban zbog user-secrets i endpointa `/api/dijagnostika`. Za svako merenje API se restartuje (prazan keš), baza je u seed stanju.

### Dijagnostika (brojač odlazaka u bazu)
- `GET  /api/dijagnostika/db-hits` – koliko puta je repertoar išao u bazu.
- `POST /api/dijagnostika/reset` – nulira brojač.

### LoadTest (u drugom terminalu, iz `NNTBioskop_Seminarski/`; API se ne pokreće sam)
| Scenario | Komanda | Šta meri |
|---|---|---|
| T1 | `dotnet LoadTest/bin/Release/net10.0/LoadTest.dll opterecenje 1` | 1000 GET sekvencijalno: prosek, p50, p95, max, req/s, odlasci u bazu |
| T2 | `dotnet LoadTest/bin/Release/net10.0/LoadTest.dll opterecenje 10` | isto, 10 paralelnih |
| T3 | `dotnet LoadTest/bin/Release/net10.0/LoadTest.dll svezina <lozinka admina>` | PUT filma pa odmah GET, 10 puta; koliko puta stigla stara vrednost |
| T4 | `dotnet LoadTest/bin/Release/net10.0/LoadTest.dll stampede` | 20 istovremenih GET na prazan keš; broj odlazaka u bazu |

Lozinka admina (korisnik `admin`) je `@adminPassword` u `RestWebApi/RestWebApi.http`.

### Pravila merenja
- Svako merenje 3×, Release build, isti seed.
- Pre svakog ponavljanja: ugasi stari API (po PID-u), pokreni novi, baza u seed stanju.
- **Posle T3** vrati film 1 na seed: `UPDATE Film SET DatumIzmene='2026-12-11 00:00:00' WHERE Id=1` (svaki PUT postavlja `DatumIzmene = DateTime.Now`).
- Tvrdnja „bolje je“ samo uz broj; poredi opsege p95 po ponavljanjima, ne samo proseke.

### Ručna proba bez LoadTest-a
1. Pokreni API u modu `Memory`, pa `GET /api/filmovi/na-repertoaru` više puta, pa `GET /api/dijagnostika/db-hits` → 1.
2. Uradi `PUT /api/filmovi/1` (Admin token) pa ponovo GET → vidi staru vrednost (B).
3. Ponovi sa `MemoryInvalidate` ili `Hybrid` → vidi novu vrednost, brojač poraste za 1 po izmeni.

## 3. Rezultati (3 ponavljanja, prosek)
| | A | B | C | D |
|---|---|---|---|---|
| T1 p95 (ms) | 14,61 | 0,90 | 0,78 | 2,50 |
| T2 p95 (ms) | 34,54 | 2,41 | 1,48 | 2,82 |
| T2 odlasci u bazu | 1000 | 10 | 10 | 1 |
| T3 stara vrednost | 0/10 | 10/10 | 0/10 | 0/10 |
| T4 odlasci u bazu | – | 20/20/20 | – | 1/1/1 |

Detalji i pojedinačna ponavljanja: `docs/03-istrazivacka-tema.md`, sirovi ispis u `temp/Task16…19-beleske.md`.
