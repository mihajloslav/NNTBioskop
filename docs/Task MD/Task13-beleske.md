# Task 13 – Ručna provera API-ja

Komit poruka: `Dodao sam HTTP zahteve za proveru API-ja`

## Novi i izmenjeni fajlovi
- `RestWebApi/RestWebApi.http` – izmenjen (bio samo promenljiva `@RestWebApi_HostAddress` i komentar o `/weatherforecast`-u iz Task 1); sada 72 zahteva grupisana po kontroleru: Auth, Zanrovi, Glumci, Filmovi, Sale, Projekcije, Karte, Brisanje filmova.
- `docs/05-taskovi.md`, `docs/04-plan-implementacije.md` – čekirani (u `.gitignore`).
- Kod aplikacije nije menjan.

## Struktura fajla
- Na vrhu promenljive: `@host`, `@adminUser`, `@adminPassword`, `@korisnikUser/Email/Password`, `@buducaProjekcija = 100`, `@pocetaProjekcija = 1`, `@sedisteSala1 = 1`, `@sedisteSala2 = 121`.
- Naslov svakog zahteva: `### Opis (STATUS)`; očekivani status je u zagradi.
- Tokeni po obrascu Vežbi 10: `# @name loginAdmin` + `@adminToken = {{loginAdmin.response.body.$.token}}`, isto `loginKorisnik` / `@korisnikToken`.
- Lanac zahteva: entiteti koje fajl sam pravi (žanr, glumac, filmovi A i B, sala, projekcija) koriste `{{createX.response.body.$.id}}`, pa se ne dira seed (PUT, DELETE i dodela uloge rade nad filmom A / B, ne nad seed filmovima).
- `{{$timestamp}}` u nazivu žanra i sale – naziv je jedinstven, pa zahtev ne puca na 409 pri ponovnom pokretanju.

## Rezultati provere
Fajl nije izvršen iz Ridera nego malom skriptom (scratchpad, Python `urllib`) koja parsira sam `RestWebApi.http` (promenljive, `@name` reference, `$timestamp`), šalje zahteve redom na `http://localhost:5226` i poredi status sa onim iz naslova. Build: 0 upozorenja, 0 grešaka. API pokrenut sa `--launch-profile http`.

Prvo pokretanje na seed bazi: **72/72 zahteva – očekivani status = dobijeni status.**

| # | Zahtev | Metoda i putanja | Očekivano | Dobijeno | Poklapa |
|---|--------|------------------|-----------|----------|---------|
| 1 | Register: novi korisnik | POST /api/auth/register | 201 | 201 | da |
| 2 | Register: zauzeto korisnicko ime i email | POST /api/auth/register | 409 | 409 | da |
| 3 | Register: slaba lozinka | POST /api/auth/register | 400 | 400 | da |
| 4 | Register: prazna polja i los email | POST /api/auth/register | 400 | 400 | da |
| 5 | Login: admin | POST /api/auth/login | 200 | 200 | da |
| 6 | Login: obican korisnik | POST /api/auth/login | 200 | 200 | da |
| 7 | Login: pogresna lozinka | POST /api/auth/login | 401 | 401 | da |
| 8 | Login: nepostojeci nalog | POST /api/auth/login | 401 | 401 | da |
| 9 | Login: prazno telo | POST /api/auth/login | 400 | 400 | da |
| 10 | Zanrovi: lista, anonimno | GET /api/zanrovi | 200 | 200 | da |
| 11 | Zanrovi: novi zanr kao admin | POST /api/zanrovi | 201 | 201 | da |
| 12 | Zanrovi: duplikat postojeceg zanra | POST /api/zanrovi | 409 | 409 | da |
| 13 | Zanrovi: prazan naziv | POST /api/zanrovi | 400 | 400 | da |
| 14 | Zanrovi: bez tokena | POST /api/zanrovi | 401 | 401 | da |
| 15 | Zanrovi: token obicnog korisnika | POST /api/zanrovi | 403 | 403 | da |
| 16 | Glumci: novi glumac kao admin | POST /api/glumci | 201 | 201 | da |
| 17 | Glumci: prazno ime | POST /api/glumci | 400 | 400 | da |
| 18 | Glumci: bez tokena | POST /api/glumci | 401 | 401 | da |
| 19 | Glumci: token obicnog korisnika | POST /api/glumci | 403 | 403 | da |
| 20 | Filmovi: repertoar, anonimno | GET /api/filmovi/na-repertoaru | 200 | 200 | da |
| 21 | Filmovi: detalji filma 1, anonimno | GET /api/filmovi/1 | 200 | 200 | da |
| 22 | Filmovi: nepostojeci film | GET /api/filmovi/999999 | 404 | 404 | da |
| 23 | Filmovi: novi film kao admin | POST /api/filmovi | 201 | 201 | da |
| 24 | Filmovi: drugi film, bice obrisan | POST /api/filmovi | 201 | 201 | da |
| 25 | Filmovi: nepostojeci zanr u telu | POST /api/filmovi | 404 | 404 | da |
| 26 | Filmovi: neispravno telo | POST /api/filmovi | 400 | 400 | da |
| 27 | Filmovi: kreiranje bez tokena | POST /api/filmovi | 401 | 401 | da |
| 28 | Filmovi: kreiranje sa tokenom obicnog korisnika | POST /api/filmovi | 403 | 403 | da |
| 29 | Filmovi: izmena filma A | PUT /api/filmovi/2002 | 204 | 204 | da |
| 30 | Filmovi: izmena nepostojeceg filma | PUT /api/filmovi/999999 | 404 | 404 | da |
| 31 | Filmovi: izmena sa neispravnim telom | PUT /api/filmovi/2002 | 400 | 400 | da |
| 32 | Filmovi: izmena bez tokena | PUT /api/filmovi/2002 | 401 | 401 | da |
| 33 | Filmovi: izmena sa tokenom obicnog korisnika | PUT /api/filmovi/2002 | 403 | 403 | da |
| 34 | Filmovi: dodela uloge glumcu u filmu A | POST /api/filmovi/2002/uloge | 204 | 204 | da |
| 35 | Filmovi: isti glumac ponovo u istom filmu | POST /api/filmovi/2002/uloge | 409 | 409 | da |
| 36 | Filmovi: uloga u nepostojecem filmu | POST /api/filmovi/999999/uloge | 404 | 404 | da |
| 37 | Filmovi: uloga za nepostojeceg glumca | POST /api/filmovi/2002/uloge | 404 | 404 | da |
| 38 | Filmovi: uloga bez naziva lika | POST /api/filmovi/2002/uloge | 400 | 400 | da |
| 39 | Filmovi: uloga bez tokena | POST /api/filmovi/2002/uloge | 401 | 401 | da |
| 40 | Filmovi: uloga sa tokenom obicnog korisnika | POST /api/filmovi/2002/uloge | 403 | 403 | da |
| 41 | Filmovi: detalji izmenjenog filma A, anonimno | GET /api/filmovi/2002 | 200 | 200 | da |
| 42 | Sale: nova sala 2x3 kao admin | POST /api/sale | 201 | 201 | da |
| 43 | Sale: duplikat postojece sale | POST /api/sale | 409 | 409 | da |
| 44 | Sale: neispravno telo | POST /api/sale | 400 | 400 | da |
| 45 | Sale: bez tokena | POST /api/sale | 401 | 401 | da |
| 46 | Sale: token obicnog korisnika | POST /api/sale | 403 | 403 | da |
| 47 | Projekcije: slobodna mesta buduce projekcije, anonimno | GET /api/projekcije/100/slobodna-mesta | 200 | 200 | da |
| 48 | Projekcije: slobodna mesta nepostojece projekcije | GET /api/projekcije/999999/slobodna-mesta | 404 | 404 | da |
| 49 | Projekcije: nova projekcija filma A u novoj sali | POST /api/projekcije | 201 | 201 | da |
| 50 | Projekcije: preklapanje sa postojecom projekcijom u istoj sali | POST /api/projekcije | 409 | 409 | da |
| 51 | Projekcije: nepostojeci film | POST /api/projekcije | 404 | 404 | da |
| 52 | Projekcije: nepostojeca sala | POST /api/projekcije | 404 | 404 | da |
| 53 | Projekcije: pocetak u proslosti i cena 0 | POST /api/projekcije | 400 | 400 | da |
| 54 | Projekcije: bez tokena | POST /api/projekcije | 401 | 401 | da |
| 55 | Projekcije: token obicnog korisnika | POST /api/projekcije | 403 | 403 | da |
| 56 | Karte: moje karte bez tokena | GET /api/karte/moje | 401 | 401 | da |
| 57 | Karte: kupovina bez tokena | POST /api/karte | 401 | 401 | da |
| 58 | Karte: kupovina sedista 1 za buducu projekciju | POST /api/karte | 201 | 201 | da |
| 59 | Karte: isto sediste ponovo | POST /api/karte | 409 | 409 | da |
| 60 | Karte: projekcija je vec pocela | POST /api/karte | 409 | 409 | da |
| 61 | Karte: nepostojeca projekcija | POST /api/karte | 404 | 404 | da |
| 62 | Karte: nepostojece sediste | POST /api/karte | 404 | 404 | da |
| 63 | Karte: sediste iz druge sale | POST /api/karte | 404 | 404 | da |
| 64 | Karte: neispravni identifikatori | POST /api/karte | 400 | 400 | da |
| 65 | Karte: moje karte obicnog korisnika | GET /api/karte/moje | 200 | 200 | da |
| 66 | Karte: slobodna mesta posle kupovine | GET /api/projekcije/100/slobodna-mesta | 200 | 200 | da |
| 67 | Filmovi: brisanje filma A koji ima projekcije | DELETE /api/filmovi/2002 | 409 | 409 | da |
| 68 | Filmovi: brisanje filma B bez projekcija | DELETE /api/filmovi/2003 | 204 | 204 | da |
| 69 | Filmovi: brisanje vec obrisanog filma B | DELETE /api/filmovi/2003 | 404 | 404 | da |
| 70 | Filmovi: brisanje nepostojeceg filma | DELETE /api/filmovi/999999 | 404 | 404 | da |
| 71 | Filmovi: brisanje bez tokena | DELETE /api/filmovi/2002 | 401 | 401 | da |
| 72 | Filmovi: brisanje sa tokenom obicnog korisnika | DELETE /api/filmovi/2002 | 403 | 403 | da |

Pokrivenost statusa: 200, 201, 204, 400, 401, 403, 404, 409. Posebno traženi slučajevi: 401 (bez tokena na svakom zaštićenom endpointu), 403 (token Korisnika na svakom admin endpointu), 404 (film, projekcija, sedište iz druge sale, žanr, glumac, sala), 409 (duplikat registracije, žanr, sala, uloga, preklapanje projekcija, zauzeto sedište, počela projekcija, brisanje filma sa projekcijama), 400 (neispravno telo na svakoj komandi).

Drugo pokretanje (bez resetovanja baze): 70/72 – odstupaju tačno dva zahteva čiji naslov to najavljuje, `Register: novi korisnik` i `Karte: kupovina sedista 1` (oba 409 umesto 201).

## Čišćenje baze
Posle provere obrisano: Karta, Uloga, Projekcija, FilmZanr, Film, Glumac, Zanr, Sediste, Sala (sve što je novije od seed-a) i test korisnik (AspNetUserRoles pa AspNetUsers). Stanje: 30 Film, 16 Zanr, 60 Glumac, 3 Sala, 248 Sediste, 204 Projekcija, 0 Karta, 1 AspNetUsers, 129 Uloga. Identity brojači (npr. Film Id 2002) su napredovali i ne vraćaju se; ne smeta, ali novi filmovi iz narednih provera neće imati Id 31.
Ugašen je samo proces koji je pokrenut (`dotnet run` i njegov child, po PID-u); port 5226 je slobodan.

## Odluke
1. **Lozinka admina u `.http` fajlu kao promenljiva `@adminPassword = admin123` na vrhu.** Ista vrednost je već hardkodovana u `IdentitySeeder`-u (u git-u), pa fajl ne otkriva ništa novo, a promenljiva je na jednom mestu i vidljivo je da je razvojni podatak. Alternativa `http-client.private.env.json` (van git-a) bi učinila fajl neizvršivim bez dodatnog fajla; za produkciju bi to bio pravi izbor. Tokeni se nigde ne upisuju u fajl, uzimaju se iz odgovora logina.
2. **Test korisnik je fiksan (`test.korisnik`)**: prvo pokretanje daje 201, svako sledeće 409 (naslov to kaže). Alternativa sa nasumičnim imenom bi ostavljala korisnike u bazi i komplikovala login.
3. **Kupovina karte na seed projekciji 100 / sedište 1** – prvo pokretanje 201, ponovljeno 409 (naslov to kaže). Projekcija 100 počinje 20.12.2026. u Sali 1; sedište 121 pripada Sali 2 (404 slučaj). `@pocetaProjekcija = 1` počela je 12.12.2026.; `@buducaProjekcija` će kad datum prođe postati „počela“ (409), pa tada treba izabrati novu (ID-evi 1–204 idu po danima, 12 po danu).
4. **Preklapanje projekcija (409) se pravi nad novom salom koju fajl sam kreira** (projekcija 2035-01-01 20:00, pa 20:30), jer za seed projekcije nema GET-a koji vraća tačan početak.
5. **Brisanje**: film A ima projekciju → 409; film B nema → 204; ponovljeno → 404. Film A ostaje u bazi (čisti se SQL-om).
6. `###########` linije su razdelnici grupa. Nisu komentari u kodu nego deo `.http` sintakse (Rider ih tretira kao komentar zahteva); naslovi `###` su traženi u zadatku.

## Greške u kodu otkrivene proverom
Nijedna. Svi statusi se poklapaju sa očekivanim.

## Beleške za odbranu
- 401 vs 403: bez tokena ili sa pogrešnim tokenom → 401 (autentifikacija); validan token uloge Korisnik na admin endpointu → 403 (autorizacija). Oba su u `.http` za svaki admin endpoint.
- Login vraća isti 401 za nepoznat nalog i pogrešnu lozinku (ne otkriva da nalog postoji).
- Greške su ProblemDetails; validacija je 400 `ValidationProblem` sa listom polja, slaba lozinka je 400 (Identity greške preko `ValidationException`), duplikat je 409.
- Svaki zahtev ima status u naslovu, pa `.http` služi i kao izvršiva specifikacija API-ja za demonstraciju na odbrani.
