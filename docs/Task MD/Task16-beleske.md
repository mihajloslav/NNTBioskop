# Task 16 – Merenje varijante A (bez keša)

Komit: nema (nije menjan kod ni dodata skripta u repo; rezultati u docs/, koji je u .gitignore).

## Metod
- API: `dotnet bin/Release/net10.0/RestWebApi.dll` iz foldera `RestWebApi/` (isti content root kao `dotnet run`), `ASPNETCORE_ENVIRONMENT=Development`, `ASPNETCORE_URLS=http://localhost:5226`. Razlog umesto `dotnet run`: jedan proces (nema child-a), pa se gasi tačno po PID-u; Release potvrđen putanjom `bin/Release` i `dotnet build -c Release`. Development je potreban za user-secrets (Jwt:Key, connection string) i `/api/dijagnostika/*`.
- LoadTest: Release DLL, `--oznaka A`. Svaki run (9 ukupno = 3 ponavljanja × T1/T2/T3): kill starog API-ja po PID-u → film 1 `DatumIzmene` na seed → novi API → scenario → vraćanje `DatumIzmene`.
- Pomoćne skripte su u scratchpad-u (nisu u repou): sql.sh (sqlcmd preko docker exec, lozinka iz user-secrets), stanje.sh, start.sh, merenje.sh.
- T4 nije predviđen za A (tabela T4 ima samo B i D) – nije mereno.

## Greška u mom prvom pokušaju (odbačeno)
Prvi niz od 9 run-ova pokrenuo sam sa `dotnet RestWebApi/bin/...dll` iz foldera solution-a. Content root = radni folder, pa `appsettings.json` nije učitan: token bez iss/aud → PUT 401 u svežini („audience 'empty' is invalid“), a logovanje je bilo na podrazumevanom nivou (svaki zahtev logovan). Svi ti rezultati su nevažeći i odbačeni (CSV premešten u scratchpad/neispravno). Ponovljeno iz foldera `RestWebApi/`; u logu 0 linija „Request finished“ i token ima iss/aud. Nije greška u kodu. (Zanimljivo: API zavisi od radnog foldera za appsettings – uobičajeno ponašanje ASP.NET Core-a.)

## Sirovi rezultati (docs/rezultati/loadtest.csv, kopija u scratchpad/loadtest-A.csv)
| run | paral. | prosek | p50 | p95 | max | req/s | db zagrevanje | db merenje | neuspešnih |
|---|---|---|---|---|---|---|---|---|---|
| 1 | 1 | 8,86 | 7,45 | 14,57 | 26,75 | 112,9 | 50 | 1000 | 0 |
| 2 | 1 | 8,69 | 7,44 | 14,17 | 27,11 | 115,1 | 50 | 1000 | 0 |
| 3 | 1 | 8,87 | 7,46 | 15,08 | 27,64 | 112,7 | 50 | 1000 | 0 |
| prosek | 1 | 8,81 | 7,45 | 14,61 | 27,17 | 113,6 | | 1000 | |
| 1 | 10 | 21,69 | 20,08 | 28,18 | 333,55 | 459,5 | 50 | 1000 | 0 |
| 2 | 10 | 27,01 | 24,20 | 40,28 | 253,37 | 368,9 | 50 | 1000 | 0 |
| 3 | 10 | 24,84 | 22,92 | 35,17 | 340,03 | 401,5 | 50 | 1000 | 0 |
| prosek | 10 | 24,51 | 22,40 | 34,54 | 308,98 | 410,0 | | 1000 | |

Svežina (3 ponavljanja): 10/10 PUT 204, 0 zastarelih, 10 novih, brojač 21 (1 + 2×10).

## Tumačenje (bez zaključaka o kešu)
- Bez keša svaki GET ide u bazu: 1000 od 1000 (+50 zagrevanje).
- Sekvencijalno su ponavljanja stabilna (p95 14,17–15,08). Paralelno p95 varira 28–40 ms, max ~250–340 ms (verovatno prvi zahtevi/JIT/konekcije – nije ispitivano), pa će poređenje B/C/D u T2 biti pouzdano samo za razlike veće od tog raspona.
- Uslovi: videti „Uslovi merenja“ u 03-istrazivacka-tema.md.

## Za potvrdu
1. Kolona db hitova: samo 1000 (potvrđeno).
2. Skriptu za automatizaciju nisam dodao u repo; ako želiš `scripts/merenje.sh` (Task 20 će ponavljati isto za B/C/D), predlog komita: `Dodao sam skriptu za ponovljena merenja`.

## Dodatak: scenario `merenje` u LoadTest-u
Na zahtev: automatizacija 3× merenja u C# umesto bash skripti. Nov fajl `LoadTest/Merenje.cs`, izmene u `Options.cs` i `Program.cs`, paket `Microsoft.Data.SqlClient` 8.0.0 (+ direktan `Microsoft.Bcl.Cryptography` 10.0.16 zbog NU1903 upozorenja na tranzitivnu 10.0.15).
`dotnet run --project LoadTest -c Release -- --scenario merenje --oznaka A --lozinka ... [--ponavljanja 3] [--testovi t1,t2,t3] [--baza ...|env LOADTEST_CONNECTION_STRING]`
Pre svakog testa: provera seed stanja + vraćanje `DatumIzmene` filma 1 (ako je zadata baza), start API-ja (Release DLL iz foldera RestWebApi/, Development), test, kill procesa (tree), ponovo vraćanje filma. Na kraju ispisuje proseke. Proba (1 ponavljanje, 200 zahteva, t1–t4, CSV u scratchpad): 0 neuspešnih, baza i film 1 u seed stanju, nema preostalih procesa. Pre pokretanja: `dotnet build RestWebApi -c Release`.

## Ispravka: LoadTest uprošćen (posle poništenog komita 4c3076d)
Komit sa scenarijem `merenje` je poništen (reset na d7bbcc0). LoadTest je sada jedan fajl `Program.cs` (~145 linija), bez paketa, bez CSV-a i bez pokretanja API-ja. Upotreba: `opterecenje [paralelizam]`, `svezina <lozinka>`, `stampede`; rezultat se ispisuje u konzolu. p95 = 950. najmanja od 1000 (isto kao ranije nearest-rank). Merenja A iz Task 16 (CSV, 3×) rađena starom verzijom sa istom metodom i ostaju; stari CSV je `docs/rezultati/loadtest.csv`. Za B/C/D se prepisuju brojevi iz konzole u tabelu.
Provera nove verzije: opterecenje 1 → p95 14,42 ms, db 1000; opterecenje 10 → p95 21,40 ms (u starim merenjima 28–40 ms – T2 ima veliko rasipanje), db 1000; svezina 0/10 stara, db 20; stampede db 20.
