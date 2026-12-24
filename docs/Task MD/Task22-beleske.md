# Task 22 – Dokumentacija: poglavlje 3, veza zahtev → kod, literatura

Komit: nema (docs/ i temp/ su u .gitignore, kod nije menjan).

## Izmene u docs/dokumentacija/Projektna_dokumentacija_NNTBioskop.docx (34 strane)
- Po zahtevu korisnika obrisani okviri „УПУТСТВО ЗА СТУДЕНТА“ (sva tri) i pasus „Напомене“ sa pocetka.
- Nov odeljak 2.6 „Веза захтев → спецификација → код“: tabela ФЗ-01..12 i НФЗ-01..05 → komanda/upit → fajl (+ link na repo github.com/mihajloslav/NNTBioskop). Stavljen na kraj poglavlja 2 jer sablon nema posebno mesto, a uvod sablona trazi tu vezu.
- Poglavlje 3 (3.1–3.6) iz docs/03: opis problema, mesto teme (Slika 6, temp/Task21/dot/tema.dot), postavka (varijante A–D, podaci, T1–T4, uslovi), rezultati (Tabela 4 sa opsezima p95, Slika 7 = docs/rezultati/grafikon-kesiranje.png), tumacenje i ogranicenja + „Za razmisljanje“, Tabela 5 „koje se operacije kesiraju i zasto“, zakljucak.
- Literatura: materijali predmeta, Microsoft dokumentacija (caching/HybridCache, EF Core, Identity/JWT), MediatR, FluentValidation, AI alat (Claude kroz Claude Code) sa opisom upotrebe – korisnik treba da proveri da li opis odgovara.
- Redovi tabela vise se ne lome preko strane (cantSplit).

## Generator
Sve je u temp/Task21/generisi.py (jedan generator za ceo dokument): `python3 -I temp/Task21/generisi.py <radni_folder>`.

## Za proveru
- Brojevi u 3.4/3.6 prepisani iz docs/03 (provereni u Task 20).
- Dokument nije otvaran u Word-u (render u LibreOffice-u).
