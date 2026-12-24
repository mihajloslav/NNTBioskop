# Task 19 – Varijanta D (HybridCache)

Komit (predlog): `Dodao sam HybridCache i zastitu od stampede-a`. Ne komituju se temp/ ni docs/.

## Kod
- Paket `Microsoft.Extensions.Caching.Hybrid` **10.11.1** (poslednja 10.x stabilna; 11.x je za net11), kompatibilan sa net10.0; `dotnet list package --vulnerable --include-transitive` za Application: bez ranjivosti.
- `Program.cs`: `AddHybridCache()` (bez distribuiranog keša -> samo L1).
- `CacheMode.Hybrid`; `GetRepertoarQuery`: za Hybrid `hybridCache.GetOrCreateAsync(CacheKeys.Repertoar, async ct => await UcitajIzBaze(ct), new HybridCacheEntryOptions { Expiration = 60 s }, cancellationToken: ...)`.
- 5 komandi (Create/Update/Delete film, DodajUlogu, CreateProjekcija): `else if (Mode == Hybrid) await hybridCache.RemoveAsync(CacheKeys.Repertoar, ct)` posle SaveChangesAsync. None/Memory/MemoryInvalidate nepromenjeni.
- Build: 0 upozorenja, 0 gresaka.
- Lambda `async ct => await ...` potrebna jer overload sa method group-om ne moze da zakljuci tipove.

## HybridCache vs IMemoryCache
- Stampede: IMemoryCache.GetOrCreateAsync ne zakljucava -> N istovremenih promasaja = N upita (T4 B = 20). HybridCache za isti kljuc pusta jedan poziv fabrike, ostali cekaju njegov rezultat (T4 D = 1).
- L1/L2: L1 = lokalna memorija procesa; L2 = opcioni IDistributedCache (Redis...) – nije konfigurisan, pa je ovde samo L1. Sa Redisom bi vise instanci API-ja delilo kes (i RemoveAsync brise L2, mada L1 drugih instanci ostaje do isteka).
- Serijalizacija: HybridCache zahteva da se vrednost moze serijalizovati (default System.Text.Json). FilmRepertoarDto/ProjekcijaDto su `record`-i sa konstruktorom i javnim svojstvima -> STJ ih (de)serijalizuje bez izmena; nista nije dodato. Potvrdjeno u praksi: Hybrid vraca ispravan repertoar (T3 radi).
- Cena (nadjeno pregledom DLL-a, ne merenjem): u DLL-u postoji ImmutableTypeCache – tipovi koji nisu sealed + [ImmutableObject(true)] se ne vracaju kao ista instanca iz L1, nego se pri citanju deserijalizuju. `List<FilmRepertoarDto>` je mutabilan, pa to verovatno objasnjava zasto je D sporiji od B/C u T1/T2. **Hipoteza, nije merena.**

## Metod
Isti kao Task 16–18: Release DLL iz RestWebApi/, Development, port 5226, `Cache__Mode=Hybrid`; pre svakog run-a film 1 vracen na seed SQL-om, novi proces API-ja; posle run-a gasenje po PID-u i opet vracanje filma 1. Redosled (T1, T2, svezina, T4) x 3. Skripte i sirovi ispis: scratchpad/run.sh, scratchpad/rezultati-D.txt. Nije dodavan Task.Delay (prozor je vidljiv i bez njega).

## Sirovi rezultati
| test | run | prosek | p50 | p95 | max | req/s | db (merenje + zagrevanje) |
|---|---|---|---|---|---|---|---|
| T1 | 1 | 1,34 | 1,19 | 2,10 | 26,20 | 742,2 | 0 + 1 |
| | 2 | 1,61 | 1,46 | 2,57 | 24,08 | 618,7 | 0 + 1 |
| | 3 | 1,46 | 1,21 | 2,84 | 16,74 | 683,9 | 0 + 1 |
| | prosek | 1,47 | 1,29 | 2,50 | 22,34 | 681,6 | |
| T2 | 1 | 1,90 | 1,70 | 2,40 | 15,78 | 5237,4 | 0 + 1 |
| | 2 | 2,33 | 1,91 | 3,28 | 24,80 | 4277,0 | 0 + 1 |
| | 3 | 2,00 | 1,73 | 2,78 | 17,29 | 4982,1 | 0 + 1 |
| | prosek | 2,08 | 1,78 | 2,82 | 19,29 | 4832,2 | |
| T3 | 1–3 | stara 0 od 10, nova 10 od 10 | | | | | brojac 11 |
| T4 | 1–3 | 1 / 1 / 1 | | | | | |

## Poredjenje (opsezi p95, ne samo proseci)
- T1 p95: D 2,10–2,84 vs B 0,76–1,06 vs C 0,71–0,87 vs A 14,17–15,08. D se ne preklapa ni sa B ni sa C (D sporiji, ~2,8x B), a daleko je bolji od A.
- T2 p95: D 2,40–3,28 vs B 1,32–4,20 (preklapa se -> ne tvrdim razliku), vs C 1,24–1,85 (ne preklapa, D sporiji), vs A 28,18–40,28 (D daleko bolji). Propusnost D 4277–5237 req/s < B 6267–10176 i C 8425–10823.
- T2 odlasci u bazu: D 1 vs B/C 10 – stampede zastita se vidi i u zagrevanju.
- T3: D = C (0 od 10 stare, brojac 11).
- T4: D 1/1/1 vs B 20/20/20.
- Zakljucak: D resava stampede (1 umesto 20/10 odlazaka), ali u stabilnom stanju (svi pogoci) je sporiji od IMemoryCache u T1 i, prema C, u T2. Prednost nije brzina, nego zastita baze pri hladnom kesu / isteku.

## Ogranicenja
- Ista kao Task 18 (trka Remove vs GET u toku, lokalan L1, DateTime.Now u prozoru od 7 dana).
- D sporiji zbog (pretpostavljeno) deserijalizacije; moguca optimizacija: sealed + [ImmutableObject(true)] omotac umesto List<...> (menja povratni tip upita; nije radjeno – van opsega).
- Nije pronadjena greska u postojecem kodu.

## Odluke za potvrdu
1. Samo L1 (bez Redis-a), TTL 60 s, bez tagova.
2. Hybrid grana je posebna `if` grana u query-ju i `else if` u komandama (jednostavno, kao C).
3. Ne pokusavati sada optimizaciju sa immutable omotacem – predlog za Task 20 ako zelis, uz posebno merenje.

## Stanje na kraju
Baza: 30 Film, 16 Zanr, 60 Glumac, 3 Sala, 248 Sediste, 204 Projekcija, 0 Karta, 1 AspNetUsers; film 1 DatumIzmene = 2026-12-11 00:00:00. Port 5226 slobodan.
