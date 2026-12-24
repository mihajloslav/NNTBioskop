# Task 15 – LoadTest aplikacija

Komit poruka: `Dodao sam LoadTest za opterecenje, svezinu i stampede`

## Fajlovi (LoadTest/)
- `Options.cs` – parsiranje argumenata i tekst o upotrebi.
- `ApiClient.cs` – jedan `HttpClient` za ceo proces; GET repertoar (sa merenjem), login, PUT film, brojač, reset.
- `Scenariji.cs` – tri scenarija.
- `Stats.cs` – prosek, p50, p95 (nearest-rank), max.
- `CsvIzvoz.cs` – dopisivanje reda u CSV.
- `Program.cs` – ulazna tačka, Ctrl+C → `CancellationToken`, izlazni kodovi.

## Argumenti
`--scenario opterecenje|svezina|stampede`, `--url` (http://localhost:5226), `--zahtevi` (1000), `--paralelizam` (10), `--korisnik` (admin), `--lozinka` ili env `LOADTEST_ADMIN_PASSWORD`, `--izlaz`, `--oznaka`.
Izlazni kodovi: 0 ok, 1 ima neuspešnih zahteva, 2 loši argumenti, 3 API nedostupan/greška scenarija, 130 prekid.

## Odluke
1. **Lozinka admina nema podrazumevanu vrednost u kodu** (samo `--lozinka`/env) – da se lozinka ne komituje u kod. Nju traži samo scenario svežina.
2. **`--oznaka`** (npr. A/B/C/D) – nije traženo, ali bez nje se redovi u CSV-u za Task 16+ ne bi razlikovali po varijanti. Prazna je podrazumevano.
3. **Brojač:** reset na početku → zagrevanje → očitavanje → merenje → očitavanje. U CSV idu `db_zagrevanje` i `db_merenje` odvojeno. Bez keša: zagrevanje = 50, merenje = N. Sa kešom će prvi promašaj pasti u zagrevanje, pa `db_merenje` pokazuje stacionarno stanje; ukupno = zbir.
4. **Neuspešni zahtevi** (status ≠ 200 ili greška veze/timeout) se broje i ispisuju po statusu; statistika latencije je samo nad uspešnim. Izlazni kod 1 ako ih ima. Upozorenje ako je uspešnih < 20 (p95 nepouzdan).
5. **p95 = nearest-rank** (`ceil(0.95·n)`-ti najmanji). Req/s = broj zahteva / trajanje faze merenja (zid-sat, ne zbir latencija).
6. **Paralelizam** – P radnika koji vuku sledeći indeks preko `Interlocked`; uvek najviše P zahteva u letu.
7. **Svežina:** film sa najmanjim Id-jem sa repertoara. Podaci za PUT se čitaju iz `GET api/filmovi/{id}` (žanrovi stižu kao nazivi → mapiraju se u Id preko `GET api/zanrovi`). Iteracija: GET (puni keš) → PUT sa novim nazivom `"<naziv> [svezina i]"` → GET; zastarelo = naziv u GET-u ≠ novi naziv. Vraćanje filma je u `finally`, pa i pri grešci.
8. **Stampede:** 20 zadataka se postave, čeka se da su svi spremni, pa se oslobode jednim `TaskCompletionSource`-om. Pre toga se 20 konekcija otvori pozivom na db-hits (da se ne meri uspostavljanje konekcije) pa se brojač resetuje. Trajanje = do poslednjeg odgovora. Napomena za Task 19: stampede ima smisla samo na hladnom kešu, a LoadTest ne može da isprazni keš – API se mora restartovati pre pokretanja.
9. **CSV:** jedan fajl `docs/rezultati/loadtest.csv`, dopisuje se, zaglavlje se piše pri prvom upisu; zarez kao separator i tačka kao decimalni znak (InvariantCulture) da bi se lako učitavao u skripte/Excel pri uvozu. Jedan red po pokretanju, kolone: vreme_utc, oznaka, scenario, url, zahtevi, paralelizam, zagrevanje, uspesnih, neuspesnih, trajanje_ms, prosek_ms, p50_ms, p95_ms, max_ms, req_s, db_zagrevanje, db_merenje, zastarelih (nepopunjeno gde ne važi). Podrazumevana putanja: prvi `docs/` naviše od radnog foldera.
10. Bez novih NuGet paketa.

## Nalaz (nije menjano)
`UpdateFilmCommand` pri svakom PUT-u postavlja `DatumIzmene = DateTime.Now`, pa film posle svežine ne može preko API-ja da bude identičan seed-u (razlikuje se samo `DatumIzmene`). Posle provere sam ga vratio SQL-om na `2026-12-11 00:00:00`. Nije greška, samo posledica.
Takođe: u svežini PUT šalje isti naziv/opis itd., ali je `DatumIzmene` jedina razlika.

## Provera (API u Debug-u, nije zvanično merenje)
Build: 0 upozorenja, 0 grešaka.

| Scenario | Očekivano | Dobijeno |
|---|---|---|
| opterecenje 200, paralelizam 1 | 0 neuspešnih; zagrevanje 50, merenje 200 | 0; 50 / 200 (p95 15,04 ms, 80,4 req/s) |
| opterecenje 200, paralelizam 10 | isto | 0; 50 / 200 (p95 53,95 ms, 292,1 req/s) |
| svezina | 0 zastarelih (nema keša) | 0 zastarelih, 10/10 PUT 204; brojač 21 (1 + 2×10) |
| stampede | brojač = 20 | 20 (98,3 ms) |
| CSV | 4 reda, smislene vrednosti | tačno; obrisan posle provere (test podaci) |
| pogrešni argumenti (nepoznat scenario, `--zahtevi 0`, `abc`, nepoznata opcija, opcija bez vrednosti, svežina bez lozinke) | poruka o upotrebi, exit 2 | tačno |
| API nedostupan | poruka, bez izuzetka | exit 3 |

Baza posle: Film 30, Zanr 16, Glumac 60, Sala 3, Sediste 248, Projekcija 204, Karta 0, AspNetUsers 1; film 1 i FilmZanr identični seed-u (uz vraćeni `DatumIzmene`).
Procesi: `dotnet run` i child ugašeni po PID-u; port 5226 slobodan.
