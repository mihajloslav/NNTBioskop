# Task 17 – Varijanta B (IMemoryCache sa TTL)

Komit (predlog): `Dodao sam kesiranje repertoara preko IMemoryCache sa TTL`. Ne komituju se temp/ ni docs/.

## Kod
- `Application/Common/CacheKeys.cs` – konstanta `Repertoar = "repertoar"`.
- `Application/Common/CacheOptions.cs` – enum `CacheMode { None, Memory }` + klasa `CacheOptions { Mode }` (podrazumevano None).
- `GetRepertoarQuery` – handler injektuje `IMemoryCache` i `IOptions<CacheOptions>`. Ako je `Mode == Memory` → `cache.GetOrCreateAsync(CacheKeys.Repertoar, ...)` sa `AbsoluteExpirationRelativeToNow = 60 s`; inače direktno u bazu. Upit je izdvojen u privatnu metodu `UcitajIzBaze`; `RepertoarDbHitCounter.Increment()` je u njoj, pa se broji samo kad se stvarno ide u bazu (unutar fabrike).
- `Program.cs` – `Configure<CacheOptions>(GetSection("Cache"))` + `AddMemoryCache()`. `appsettings.json` – `"Cache": { "Mode": "None" }`.
- Build: `dotnet build NNTBioskop_Seminarski.slnx` – 0 upozorenja, 0 grešaka.
- Za merenje je mod zadavan promenljivom okruženja `Cache__Mode=Memory` (appsettings.json ostaje na None).

## Metod
Isti kao Task 16: Release DLL iz foldera RestWebApi/, Development, port 5226, pre svakog run-a stari API ugašen po PID-u, film 1 vraćen na seed, novi proces; posle run-a opet vraćen film 1. Kontrola: podrazumevani mod None i dalje daje 1000 + 50 = 1050 odlazaka i p95 oko 14 ms (kao A). Skripte u scratchpad-u (nisu u repou). Sirovi ispis: scratchpad/rezultati-B.txt.

## Sirovi rezultati
| test | run | prosek | p50 | p95 | max | req/s | db (merenje + zagrevanje) |
|---|---|---|---|---|---|---|---|
| T1 (par. 1) | 1 | 0,66 | 0,61 | 0,88 | 10,95 | 1505,4 | 0 + 1 |
| | 2 | 0,60 | 0,55 | 0,76 | 9,97 | 1669,6 | 0 + 1 |
| | 3 | 0,75 | 0,67 | 1,06 | 17,02 | 1336,0 | 0 + 1 |
| | prosek | 0,67 | 0,61 | 0,90 | 12,65 | 1503,7 | |
| T2 (par. 10) | 1 | 1,05 | 0,94 | 1,71 | 4,18 | 9437,6 | 0 + 10 |
| | 2 | 1,59 | 1,09 | 4,20 | 17,07 | 6267,1 | 0 + 10 |
| | 3 | 0,98 | 0,81 | 1,32 | 9,89 | 10175,7 | 0 + 10 |
| | prosek | 1,21 | 0,95 | 2,41 | 10,38 | 8626,8 | |
| T3 | 1–3 | stara vrednost 10 od 10, nova 0 od 10 | | | | | brojač 1 |
| T4 | 1–3 | 20 / 20 / 20 odlazaka u bazu | | | | | |

## Tumačenje (samo A i B)
- A → B, T1: p95 sa 14,61 na 0,90 ms (opsezi A 14,17–15,08 i B 0,76–1,06 se ne preklapaju); odlasci u bazu 1000 → 1 (prvi promašaj pao u zagrevanje, pa u merenju 0).
- T2: p95 sa 34,54 (opseg A 28,18–40,28) na 2,41 (opseg B 1,32–4,20). Najgori B (4,20) je daleko ispod najboljeg A (28,18), pa je pad veći od rasipanja iz A. Rasipanje unutar B je relativno veliko (1,32–4,20), pa razliku između B i kasnijih C/D u T2 treba tumačiti oprezno.
- T2 odlasci u bazu = 10, ne 1: prvih 10 paralelnih zagrevajućih zahteva svi promaše prazan keš – ista pojava kao stampede u T4.
- T3: sa B stiže stara vrednost 10 od 10 puta; PUT je 204, ali keš živi do isteka 60 s. Brojač 1.
- T4: 20 istovremenih na prazan keš → 20 odlazaka u bazu u sva 3 puta, **bez** veštačkog Task.Delay; prozor je dovoljno širok i bez njega (prvi upit traje desetak ms, svih 20 zahteva stigne pre nego što se keš popuni). Task.Delay nije korišćen.
- Ograničenja: videti „Услови мерења“ u 03-istrazivacka-tema.md (ista mašina, 3 ponavljanja).

## Odluke za potvrdu
1. Enum `CacheMode` trenutno ima samo `None` i `Memory`; `MemoryInvalidate` i `Hybrid` se dodaju u Task 18/19 (nisu uvedeni kao mrtve vrednosti). Ako želiš sve 4 vrednosti odmah, javi.
2. Opcija ide kroz `IOptions<CacheOptions>` (standardni obrazac), a ne pročitana ručno u Program.cs i prosleđena handleru.
3. Nepoznata vrednost u `Cache:Mode` baca grešku pri bindovanju (nije tiho None).
4. Nema Task.Delay u fabrici – nije bio potreban.
5. Nije pronađena greška u postojećem kodu.

## Stanje na kraju
Baza: 30 Film, 16 Zanr, 60 Glumac, 3 Sala, 248 Sediste, 204 Projekcija, 0 Karta, 1 AspNetUsers; film 1 DatumIzmene = 2026-12-11 00:00:00. Port 5226 slobodan, nema preostalih procesa API-ja.
