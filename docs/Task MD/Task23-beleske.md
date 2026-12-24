# Task 23 – Prezentacija (~10 min)

Komit: nema (docs/ i temp/ su u .gitignore, kod nije menjan).

- Fajl: `docs/dokumentacija/Prezentacija_NNTBioskop_tema7.pptx` (11 slajdova, cirilica).
- Stil: pravljeno nad sablonom vezbi (`temp/Vezbe 07/...CQRS.pptx`) – isti naslovni slajd sa logotipima UB/FON/Ξ/LabSI, isti master (naslov, isprekidana linija, podnozje „φον | Ξ | πα“, broj slajda), iste boje (04617B, DBF5F9, DFF0E3, F9DEDB, kod F3F5F7/Consolas sa bojenjem sintakse). Na naslovnom: „Пројекат – тема 7“, ime i indeks umesto predavaca.
- Generator: `temp/Task23/prezentacija.py` (python-pptx u venv-u u scratchpad-u: `python -m venv venv && venv/bin/pip install python-pptx`).
- Slajdovi: 1 naslov, 2 problem, 3 sistem ukratko (hibrid, DbContext = UoW), 4 tok zahteva (Controller → MediatR → ValidationBehavior → Handler → kes → EF Core) + kod, 5 varijante A–D + kod invalidacije, 6 kako je mereno, 7 rezultati (tabela + 3 broja), 8 grafikon, 9 stampede i cena HybridCache-a, 10 sta keshiram a sta ne i zasto, 11 ogranicenje i zakljucak + link na kod i demo.
- Beleske govornika (speaker notes) na svakom slajdu – ~1 min po slajdu.
- Provera: validate.py PASSED; render u LibreOffice-u pregledan, bez preklapanja i prelivanja teksta. U PowerPoint-u nije otvarano.
