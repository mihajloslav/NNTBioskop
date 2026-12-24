# Task 20 – Konacna merenja i grafikon

Komit: nema (nema izmena koda; docs/ i temp/ nisu u git-u).

## 1. Provera T1–T3
Prosek pojedinacnih ponavljanja iz temp/Task16–19-beleske.md (racunato skriptom) jednak je tabelama u docs/03 za A, B, C, D (prosek, p50, p95, max, req/s; T1 i T2). Nepoklapanja nema. Ponovno merenje nije radjeno. (Task 19 je komitovan: 6c2bc91.)

## 2. T4 za A i C (novo merenje)
Release, svez proces API-ja za svako ponavljanje (gasen po PID-u), seed baza (30/16/60/3/248/204/0/1, film 1 DatumIzmene 2026-12-11), `LoadTest stampede`.
| varijanta | run 1 | run 2 | run 3 |
|---|---|---|---|
| A (Cache__Mode=None) | 20 | 20 | 20 |
| C (MemoryInvalidate) | 20 | 20 | 20 |
Ocekivanje potvrdjeno (A = C = B = 20, D = 1). Baza posle merenja identicna seed-u, port 5226 slobodan.

## 3. Grafikon
`docs/rezultati/grafikon-kesiranje.svg` i `.png`; generise ga `temp/Task20-grafikon.py` (matplotlib, `python3 temp/Task20-grafikon.py` iz korena repoa). Tri panela, log skala: p95 T1, p95 T2 (stubic = prosek, linija = min–max 3 ponavljanja), odlasci u bazu (T2 puno, T4 srafirano). Napomena: u T2 B/C je 10 odlazaka sve u zagrevanju (0 u merenju), kao u tabeli.

## 4. Zakljucak
Dodat u docs/03 (odeljak „Grafikon i zakljucak poredjenja A–D“), samo uz brojeve i opsege; napomena da je D u stabilnom stanju sporiji od B/C (T1: opseg D 2,10–2,84 vs B 0,76–1,06 i C 0,71–0,87, bez preklapanja). Uzrok nije meren. Ispravljena i recenica o T4 u „Uslovima merenja“.

## 5. Cekirano
Task 20 u docs/05-taskovi.md i dve stavke Faze 7 u docs/04-plan-implementacije.md.

## Greske u kodu
Nisu nadjene.
