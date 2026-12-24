# Task 14 – Brojač odlazaka u bazu

Komit poruka: `Dodao sam brojac odlazaka u bazu za repertoar`

## Fajlovi
- `Application/Common/RepertoarDbHitCounter.cs` – nov; statička klasa, `long` polje, `Interlocked.Increment/Read/Exchange`.
- `Application/Filmovi/Queries/GetRepertoarQuery.cs` – izmenjen; `RepertoarDbHitCounter.Increment()` neposredno pre `context.Filmovi...ToListAsync`.
- `RestWebApi/Filters/DevelopmentOnlyAttribute.cs` – nov; resource filter.
- `RestWebApi/Controllers/DijagnostikaController.cs` – nov; `GET api/dijagnostika/db-hits`, `POST api/dijagnostika/reset`; oba vraćaju `{ "repertoar": N }`.
- `RestWebApi/RestWebApi.http` – dodata sekcija DIJAGNOSTIKA (2 zahteva).
- `.gitignore` – korisnikova izmena (`docs/`), komituje se posebno na zahtev.

## Odluke
1. **Samo Development – `[DevelopmentOnly]` resource filter.** Vraća 404 van Developmenta, kao da endpoint ne postoji.
   Alternative: (a) uslovno `MapControllers` – ne ide, kontroleri se otkrivaju skupno; (b) `if (!env.IsDevelopment())` u svakoj akciji – ponavljanje, lako zaboraviti na novoj akciji; (c) uslovno uklanjanje `ApplicationPart` – komplikovano. Filter je jedan atribut na klasi i važi i za buduće akcije.
   Filter je resource filter, pa se izvršava pre model binding-a i pre akcije; nema zavisnosti od autorizacije.
2. **Anonimno (`[AllowAnonymous]`).** LoadTest ne mora da radi login samo zbog brojača; endpoint postoji samo u Developmentu, a otkriva samo jedan broj. Zaštita je okruženje, ne uloga.
   Ako bi se ikad izložio van Developmenta, treba `[Authorize(Roles = "Admin")]`.
3. **Brojač je statički, na nivou procesa** – restart API-ja ga resetuje; zato LoadTest i merenja uvek rade reset pre ponavljanja.
4. **Increment pre upita, ne pri ulasku u handler** – kad se uvede keš (Task 17+), brojač mora da bude unutar putanje „keš promašaj → baza“. Sada je to jedino mesto (handler = upit), pa se u kasnijim taskovima premešta zajedno sa upitom.
5. **Reset je POST** (menja stanje, nije idempotentno bezbedan za GET/prefetch).
6. Brojač se uvećava pre `ToListAsync`, pa se računa i upit koji bude otkazan/pukne – to je „pokušaj odlaska u bazu“, što je ono što merimo.

## Napomena za proveru
Launch profil `http` postavlja `ASPNETCORE_ENVIRONMENT=Development` i pregazi spoljašnju promenljivu. Za Production test pokrenuto je sa `--no-launch-profile`, `ASPNETCORE_ENVIRONMENT=Production`, `ASPNETCORE_URLS=http://localhost:5226`. User-secrets se učitavaju samo u Developmentu, pa su `ConnectionStrings__Bioskop` i `Jwt__Key` prosleđeni kao promenljive okruženja (pročitane iz user-secrets, nisu ispisivane).

## Rezultati provere
Build: 0 upozorenja, 0 grešaka.

| Zahtev | Očekivano | Dobijeno |
|---|---|---|
| POST api/dijagnostika/reset | 200, 0 | 200, 0 |
| 5× GET na-repertoaru, pa GET db-hits | 5 | 5 |
| + GET api/filmovi/1 + još 1× na-repertoaru | 6 (film/1 ne uvećava) | 6 |
| reset, 50 paralelnih GET na-repertoaru (xargs -P 50) | 50 | 50 |
| POST reset | 0 | 0 |
| Production: GET db-hits | 404 | 404 |
| Production: POST reset | 404 | 404 |
| Production: GET na-repertoaru (nepromenjeno) | 200 | 200 |

Baza (nepromenjena): Film 30, Zanr 16, Glumac 60, Sala 3, Sediste 248, Projekcija 204, Karta 0, AspNetUsers 1.
Procesi: pokrenuti `dotnet run` i njihovi child procesi ugašeni po PID-u; ništa ne ostaje.

## ISPRAVKA (Task 15)
`[DevelopmentOnly]` (`RestWebApi/Filters/DevelopmentOnlyAttribute.cs`) više ne postoji. Dijagnostika (`GET api/dijagnostika/db-hits`, `POST api/dijagnostika/reset`) je anonimna u svim okruženjima. Odluka 1 i redovi „Production: 404“ u tabeli iznad više ne važe; odluka 2 (anonimno) ostaje, ali bez zaštite okruženjem.
