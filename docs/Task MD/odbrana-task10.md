# Odbrana – Task 10 (Sale, projekcije, slobodna mesta)

## Sala i sedišta
- `CreateSalaCommand` generiše sva sedišta (Red 1..N, Broj 1..M) i snima ih jednim `SaveChangesAsync` = jedna transakcija (DbContext je Unit of Work).
- Gornje granice: najviše **30 redova** i **50 sedišta po redu** (do 1500 sedišta). Seed sale imaju 120, 80 i 48 mesta. Limit sprečava da jedan zahtev ubaci desetine hiljada redova odjednom.
- Numeracija od 1, kao u seed-u. Unique indeks `(SalaId, Red, Broj)` štiti od duplikata, a unique indeks na `Sala.Naziv` daje 409 za duplikat naziva.

## Preklapanje projekcija
- Interval projekcije je poluotvoren: `[Pocetak, Pocetak + Film.TrajanjeMin)`.
- Uslov preklapanja: `postojeca.Pocetak < noviKraj && postojeca.Pocetak + trajanje > noviPocetak`. EF ga prevodi u SQL (`DATEADD`), pa se provera radi u bazi.
- Projekcija koja počinje tačno kad prethodna završi nije konflikt (provereno: 18:00 + 107 min → 19:47 je prošlo sa 201).
- Preklapanje u istoj sali → `ConflictException` → 409.
- Film ili sala ne postoje → `NotFoundException` → 404.

## Početak u prošlosti
- Odbija se u validatoru (400): `Pocetak > DateTime.Now`.
- Razlog: projekcija koja je već počela nema smisla, a Task 12 (kupovina) ionako traži „projekcija nije počela".
- Ograničenje: poređenje je sa lokalnim vremenom servera, što je u redu dok server i korisnici žive u istoj vremenskoj zoni.

## Šta POST vraća
- Projekcija: 201 `CreatedAtAction` na `GetSlobodnaMesta` (jedini GET vezan za tu projekciju).
- Sala: 201 bez `Location` zaglavlja, jer ne postoji GET za salu. Nisam izmišljao lažnu putanju. (Zanr u Tasku 9 pokazuje na `GetAll`, a za sale ni to ne postoji.)
- Komande vraćaju samo `{ id }`; entitet nikad ne izlazi iz API-ja.

## Slobodna mesta – zašto NIJE keširano
- Menja se svakom kupovinom karte. Zastareo odgovor bi dozvolio da korisnik pokuša da kupi već zauzeto mesto, a to je upravo „zastareo podatak" iz teme 7.
- Upit je jedan SQL: sedišta sale projekcije bez karte (`NOT EXISTS` nad `Karte`), `AsNoTracking`, DTO preko `Select`.
- Konzistentnost se na kraju ipak štiti unique indeksom `(ProjekcijaId, SedisteId)` na `Karta` (Task 12).
- Odgovor na pitanje „zašto se neki GET kešira, a neki ne": repertoar se retko menja (samo `PUT /filmovi/{id}` od Admina) i čita se često → keš. Slobodna mesta se menjaju često, a tačnost je presudna → bez keša.

## Provereno (HTTP)
| Zahtev | Status |
|---|---|
| POST sala 4×5 | 201, 20 sedišta u bazi |
| Duplikat sale | 409 |
| Neispravni podaci sale | 400 |
| POST projekcija | 201 |
| Preklapanje u istoj sali (3 slučaja) | 409 |
| Nepostojeći film / sala | 404 |
| Početak u prošlosti, cena 0 | 400 |
| GET slobodna-mesta (projekcija 1) | 200, 120 mesta |
| GET slobodna-mesta (nepostojeća) | 404 |
