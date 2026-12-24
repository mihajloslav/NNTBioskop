# Task 11 – Identity i JWT (komit 6526ac5)

Komit poruka: `Dodao sam Identity i JWT autentifikaciju`

## Novi fajlovi
- `Infrastructure/Services/IJwtService.cs` – `GenerateToken(id, userName, roles)`.
- `Infrastructure/Services/JwtTokenService.cs` – claim-ovi NameIdentifier, Name, po jedan Role; issuer/audience/key iz `IConfiguration`; važi 60 min; HS256.
- `Infrastructure/IdentitySeeder.cs` – izdvojen seed uloga (Admin, Korisnik) i admin naloga iz `Program.cs`, bez promene ponašanja (admin / admin123 su i dalje hardkodovani).
- `Application/Exceptions/AuthException.cs` – jedna poruka za nepoznat nalog i pogrešnu lozinku.
- `Application/Auth/Commands/RegisterCommand.cs` – validator (ime, prezime, korisničko ime, email, lozinka) + handler: `CreateAsync` + `AddToRoleAsync("Korisnik")`, vraća Id.
  - Duplikat korisničkog imena ili emaila → `ConflictException` (409).
  - Ostale greške Identity-ja (npr. lozinka) → `ValidationException` sa `IdentityResult.Errors` (400, isti format kao ValidationProblem).
- `Application/Auth/Commands/LoginCommand.cs` – `FindByNameAsync` + `CheckPasswordAsync` + `GetRolesAsync`, vraća token.
- `RestWebApi/Controllers/AuthController.cs` – `POST api/auth/register` (201 `{ id }`), `POST api/auth/login` (200 `{ token }`).

## Izmenjeni fajlovi
- `Infrastructure/Infrastructure.csproj` – paket `System.IdentityModel.Tokens.Jwt`.
- `RestWebApi/Program.cs` – `AddScoped<IJwtService, JwtTokenService>`, `AddAuthentication` + `AddJwtBearer` (ValidateIssuer/Audience/Lifetime/IssuerSigningKey = true), `AddAuthorization`, `UseAuthentication` pre `UseAuthorization`, poziv `IdentitySeeder`-a.
- `RestWebApi/appsettings.json` – `Jwt:Issuer`, `Jwt:Audience`.
- `RestWebApi/ErrorHandling/GlobalExceptionHandler.cs` – `AuthException` → 401 ProblemDetails.
- Kontroleri Filmovi, Zanrovi, Glumci, Sale, Projekcije – `[AllowAnonymous]` na GET-ovima, `[Authorize(Roles = "Admin")]` na POST/PUT/DELETE i na `POST api/filmovi/{id}/uloge`.
- `Jwt:Key` je u user-secrets (nasumičan string), nije u git-u.

## Provera (sve prošlo)
- register → 201; loša lozinka → 400; prazno telo → 400; duplikat → 409.
- login → token; pogrešna lozinka i nepoznat nalog → isti 401.
- izmena bez tokena → 401; token Korisnika → 403; admin token → 201.
- GET repertoar, film, žanrovi, slobodna mesta bez tokena → 200.
- izmenjen payload (uloga → Admin) → 401; istekao token → 401.
- 401 i 403 izlaze kao ProblemDetails (`UseStatusCodePages` + `AddProblemDetails`), dodatnih izmena nije trebalo.
- Posle testova obrisani test korisnik i žanr; baza je kao seed (16 žanrova, 1 korisnik).

## Odluke
- Duplikat korisnika → 409 (konflikt sa postojećim resursom), loša lozinka → 400. Mana: 409 otkriva da nalog postoji; poruka je generička za korisničko ime i email. Rate limiting nije dodat (nije deo taska).
- Poruke Identity-ja (npr. o dužini lozinke) ostale su na engleskom.
- Admin kredencijali su i dalje hardkodovani u seed-u (`AdminUser:*` ne postoji u konfiguraciji).

## Beleške za odbranu
- **401 vs 403:** 401 = ne znamo ko si (nema tokena, loš, istekao, pogrešni kredencijali); 403 = znamo ko si, ali uloga nema pravo.
- **Isti 401 za nepoznat nalog i pogrešnu lozinku:** sprečava otkrivanje koja korisnička imena postoje.
- **JWT:** `header.payload.signature`, Base64Url; potpisan, ne šifrovan – payload se može pročitati, ali se ne može izmeniti bez poništavanja potpisa; zato u token ne idu osetljivi podaci.
- **Jwt:Key u secrets:** ko zna ključ, može da potpiše token sa ulogom Admin; Issuer i Audience nisu tajni pa su u appsettings.json.
- Pravila pristupa su u atributima, handleri i validatori se ne menjaju. Admin se ne bira pri registraciji.
