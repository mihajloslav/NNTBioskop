# Task 18 – Varijanta C (IMemoryCache + brisanje kljuca pri izmeni)

Komit (predlog): `Dodao sam brisanje kesa repertoara pri izmeni`. Ne komituju se temp/ ni docs/.

## Kod
- `CacheMode` dobio vrednost `MemoryInvalidate` (None, Memory, MemoryInvalidate).
- `GetRepertoarQuery`: kesira za `Memory` i `MemoryInvalidate` (`Mode is Memory or MemoryInvalidate`), TTL 60 s ostaje; mod None neizmenjen.
- Pet komandi dobilo `IMemoryCache` + `IOptions<CacheOptions>` u konstruktor i, odmah posle `SaveChangesAsync`, `if (Mode == MemoryInvalidate) cache.Remove(CacheKeys.Repertoar)`:
  CreateFilm, UpdateFilm, DeleteFilm, DodajUlogu, CreateProjekcija.
- Ako SaveChanges baci izuzetak (npr. konflikt), Remove se ne izvrsava (nista nije promenjeno).
- Build: `dotnet build NNTBioskop_Seminarski.slnx` – 0 upozorenja, 0 gresaka.

## Koje komande menjaju repertoar
Repertoar cita: Film (NaRepertoaru + polja), nazive zanrova filma, glavne uloge + ime/prezime glumca, projekcije narednih 7 dana (+ naziv sale, cena).
| komanda | menja repertoar? | obrazlozenje |
|---|---|---|
| CreateFilm | da | novi film (moze biti NaRepertoaru) i njegovi zanrovi |
| UpdateFilm | da | polja filma, NaRepertoaru, zanrovi filma |
| DeleteFilm | da | brise film (dozvoljeno samo bez projekcija, ali moze biti NaRepertoaru=true) |
| DodajUlogu | da | nova uloga (glavna uloga ulazi u listu glumaca) |
| CreateProjekcija | da | nova projekcija u narednih 7 dana |
| CreateZanr | ne | novi zanr nema filmova; ne postoji komanda za izmenu naziva zanra |
| CreateGlumac | ne | novi glumac nema uloga; nema komande za izmenu imena |
| CreateSala | ne | nova sala nema projekcija; nema komande za izmenu naziva |
| KupiKartu | ne | repertoar ne sadrzi slobodna mesta ni karte |
| Register / Login | ne | ne diraju domen |
Nema komande koja menja postojeci zanr, glumca ili salu, pa nema promene koja bi se vidjela u repertoaru osim gore navedenih.
Napomena: Create/Delete film se invalidira uvek, i kad NaRepertoaru=false (jednostavnije, jedan dodatni promasaj u najgorem slucaju).

## Metod
Isti kao Task 16/17: Release DLL iz RestWebApi/, Development, port 5226, `Cache__Mode=MemoryInvalidate`; pre svakog run-a stari API ugasen po PID-u, film 1 vracen na seed SQL-om, novi proces; posle run-a opet vracen. Skripte u scratchpad-u, sirovi ispis: scratchpad/rezultati-C.txt. Redosled: (T1, T2, svezina) x 3.

## Sirovi rezultati
| test | run | prosek | p50 | p95 | max | req/s | db (merenje + zagrevanje) |
|---|---|---|---|---|---|---|---|
| T1 (par. 1) | 1 | 0,62 | 0,56 | 0,87 | 11,46 | 1609,8 | 0 + 1 |
| | 2 | 0,61 | 0,56 | 0,76 | 19,21 | 1624,8 | 0 + 1 |
| | 3 | 0,58 | 0,54 | 0,71 | 10,08 | 1713,3 | 0 + 1 |
| | prosek | 0,60 | 0,55 | 0,78 | 13,58 | 1649,3 | |
| T2 (par. 10) | 1 | 1,18 | 0,93 | 1,85 | 16,02 | 8425,1 | 0 + 10 |
| | 2 | 0,92 | 0,83 | 1,24 | 5,84 | 10823,0 | 0 + 10 |
| | 3 | 1,00 | 0,84 | 1,35 | 11,05 | 9931,8 | 0 + 10 |
| | prosek | 1,03 | 0,87 | 1,48 | 10,97 | 9726,6 | |
| T3 | 1–3 | stara 0 od 10, nova 10 od 10 | | | | | brojac 11 |

## Tumacenje
- T1: C je p95 0,78 ms (opseg 0,71–0,87) vs B 0,90 (0,76–1,06): opsezi se preklapaju, pa razlika B/C nije dokazan efekat. U T1/T2 nema PUT-ova, pa se C ponasa isto kao B (Remove se nikad ne zove) – i ocekuje se isto. Prema A (p95 14,61): pad sa 14,61 na 0,78 ms, opsezi se ne preklapaju.
- T2: C p95 1,48 (opseg 1,24–1,85) vs B 2,41 (1,32–4,20): C je nizi u proseku, ali opseg C lezi unutar opsega B → razlika je manja od rasipanja (B ima jedno losije ponavljanje 4,20), ne tvrdim da je C bolji od B. Prema A (28,18–40,28) pad je veci od rasipanja.
- T2 odlasci u bazu = 10 (zagrevanje), isti stampede efekat kao kod B.
- T3: svezina resena – 0 od 10 stare vrednosti (B: 10 od 10, A: 0 od 10). Cena: brojac = 11 = 1 prvi GET + 10 (po jedan po PUT-u). A ima 21, B 1. Dakle C zadrzava vecinu koristi kesa, a odlazak u bazu je vezan za izmenu, ne za citanje.
- T3 vremenski: nije merena latencija GET-a posle PUT-a (promasaj = jedan upit, ~ta mera kao A).

## Ogranicenja / rizici (za odbranu)
- Remove posle SaveChanges ima trku: GET koji je poceo citanje iz baze pre commit-a, a upisao u kes posle Remove-a, moze vratiti staru vrednost do isteka TTL 60 s. T3 je sekvencijalan pa to ne hvata. Ovo je poznato ogranicenje varijante C; TTL je sigurnosna mreza.
- Invalidacija radi samo u jednom procesu (IMemoryCache je lokalan); sa vise instanci API-ja ostale bi imale staru vrednost do TTL.
- Repertoar zavisi od `DateTime.Now` (prozor 7 dana); kes od 60 s moze 60 s da prikazuje projekciju koja je u medjuvremenu poceo – bez PUT-a, to je ogranicenje TTL-a, isto kod B.
- Nije pronadjena greska u postojecem kodu.

## Odluke za potvrdu
1. Invalidacija je inline u 5 handlera (if + Remove), bez zajednickog helpera – jednostavno, kao na vezbama. Ako zelis helper/extension, javi.
2. Create/Delete film invalidiraju uvek, ne samo kad je NaRepertoaru=true.
3. CreateZanr / CreateGlumac / CreateSala / KupiKartu ne invalidiraju (obrazlozenje gore).
4. Svezina se meri samo sekvencijalno (trku iz „Ogranicenja“ ne merimo).

## Stanje na kraju
Baza: 30 Film, 16 Zanr, 60 Glumac, 3 Sala, 248 Sediste, 204 Projekcija, 0 Karta, 1 AspNetUsers; film 1 DatumIzmene = 2026-12-11 00:00:00. Port 5226 slobodan, nema preostalih procesa API-ja.
