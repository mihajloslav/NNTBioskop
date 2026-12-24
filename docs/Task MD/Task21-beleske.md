# Task 21 – Dokumentacija: poglavlja 1 i 2

Komit: nema (docs/ i temp/ su u .gitignore, kod nije menjan).

## Rezultat
- `docs/dokumentacija/Projektna_dokumentacija_NNTBioskop.docx` – sablon `temp/Projekat/Projektna_dokumentacija_sablon_v2.docx` sa popunjenim poglavljima 1 i 2 (27 strana). Isti stilovi, tabele, fusnota/podnozje; primer „Katalog“ zamenjen bioskopom.
- Dijagrami: `docs/dokumentacija/slike/` (der, relacioni, arhitektura, aplikacioni, pristup .png); izvori `temp/Task21/dot/*.dot` (Graphviz, `dot -Tpng -Gdpi=170`).
- Generator: `python3 -I temp/Task21/generisi.py <radni_folder>` – raspakuje sablon, menja samo elemente primera (po rednom broju elementa tela), dodaje slike, pakuje u docs/dokumentacija/.

## Sta je zadrzano iz sablona
- Naslov, „Napomene“, uvod o MDA, sadrzaj, okviri „УПУТСТВО ЗА СТУДЕНТА“, opsti tekstovi odeljaka (2.1 uvod, 2.2/2.3 definicije, 2.5.2 uvodi).
- Poglavlje 3 i Literatura: netaknuti (Task 22).

## Sta je izbaceno/zamenjeno
- 2.5.1.1: skice UI nema (nema frontenda) – tekst + spisak stranica koje bi klijent imao; uklonjena napomena o screenshot-ovima i mesto za skice.
- 2.5.3: Lokalizacija i Obavestavanje zamenjeni sa „Kesiranje repertoara (tema 7)“ i „Jedinstveno postupanje sa greskama“ (sistem nema lokalizaciju ni obavestenja); uklonjeno opciono mesto za dijagram toka.
- Dodata tabela „Pregled veza“ u 1.2 (bez naslova tabele da numeracija Tabela 1–3 ostane kao u sablonu).

## Provera usklađenosti sa kodom
Poruke i ogranicenja u tabelama 2 i 3 prepisane iz validatora i handlera (FilmRules, Create*Command, KupiKartuCommand, RegisterCommand); CenaKarte <= 100000 i Pocetak u buducnosti (CreateProjekcija) dodati u VPI jer postoje u kodu, a nisu bili u 02-specifikacija.md. Brisanje sale/zanra/projekcije/korisnika nema endpoint, ali pravilo vazi u bazi (Restrict) – navedeno u SPI.

## Otvoreno
- Okviri „УПУТСТВО ЗА СТУДЕНТА“ i „Napomene“ ostavljeni – korisnik odlucuje da li se brisu u konacnoj verziji.
- Render proveren u LibreOffice-u; u Word-u nije otvaran. Validator iz docx skill-a nije pokrenut (nema lxml); svi XML delovi su ispravno formirani.
