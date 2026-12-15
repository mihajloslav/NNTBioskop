namespace LoadTest;

public enum Scenario
{
    Opterecenje,
    Svezina,
    Stampede
}

public sealed record Options(
    string Url,
    int Zahtevi,
    int Paralelizam,
    Scenario Scenario,
    string Korisnik,
    string? Lozinka,
    string? Izlaz,
    string Oznaka)
{
    public const int Zagrevanje = 50;
    public const int StampedeZahtevi = 20;
    public const int SvezinaIteracije = 10;

    public const string Upotreba = """
        Upotreba: dotnet run --project LoadTest -c Release -- [opcije]

          --scenario    opterecenje | svezina | stampede   (podrazumevano: opterecenje)
          --url         bazni URL API-ja                    (podrazumevano: http://localhost:5226)
          --zahtevi     broj merenih GET zahteva, 1-1000000 (podrazumevano: 1000; samo opterecenje)
          --paralelizam broj istovremenih zahteva, 1-1000   (podrazumevano: 10; samo opterecenje)
          --korisnik    admin korisnicko ime                (podrazumevano: admin; samo svezina)
          --lozinka     admin lozinka ili env LOADTEST_ADMIN_PASSWORD (samo svezina)
          --izlaz       putanja CSV fajla                   (podrazumevano: docs/rezultati/loadtest.csv)
          --oznaka      slobodna oznaka varijante (npr. A, B) koja ide u CSV

        Primeri:
          dotnet run --project LoadTest -c Release -- --scenario opterecenje --zahtevi 1000 --paralelizam 10
          dotnet run --project LoadTest -c Release -- --scenario svezina --lozinka ...
          dotnet run --project LoadTest -c Release -- --scenario stampede
        """;

    public static bool TryParse(string[] args, out Options options, out string greska)
    {
        options = null!;
        greska = string.Empty;

        var url = "http://localhost:5226";
        var zahtevi = 1000;
        var paralelizam = 10;
        var scenario = Scenario.Opterecenje;
        var korisnik = "admin";
        var lozinka = Environment.GetEnvironmentVariable("LOADTEST_ADMIN_PASSWORD");
        string? izlaz = null;
        var oznaka = string.Empty;

        for (var i = 0; i < args.Length; i += 2)
        {
            var naziv = args[i];
            if (i + 1 >= args.Length)
            {
                greska = $"Opcija {naziv} nema vrednost.";
                return false;
            }

            var vrednost = args[i + 1];
            switch (naziv)
            {
                case "--url":
                    if (!Uri.TryCreate(vrednost, UriKind.Absolute, out var uri) || (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps))
                    {
                        greska = $"Neispravan URL: {vrednost}";
                        return false;
                    }
                    url = vrednost.TrimEnd('/');
                    break;
                case "--zahtevi":
                    if (!int.TryParse(vrednost, out zahtevi) || zahtevi is < 1 or > 1_000_000)
                    {
                        greska = $"--zahtevi mora biti ceo broj od 1 do 1000000, dobijeno: {vrednost}";
                        return false;
                    }
                    break;
                case "--paralelizam":
                    if (!int.TryParse(vrednost, out paralelizam) || paralelizam is < 1 or > 1000)
                    {
                        greska = $"--paralelizam mora biti ceo broj od 1 do 1000, dobijeno: {vrednost}";
                        return false;
                    }
                    break;
                case "--scenario":
                    if (!Enum.TryParse(vrednost, ignoreCase: true, out scenario) || !Enum.IsDefined(scenario))
                    {
                        greska = $"Nepoznat scenario: {vrednost}";
                        return false;
                    }
                    break;
                case "--korisnik":
                    korisnik = vrednost;
                    break;
                case "--lozinka":
                    lozinka = vrednost;
                    break;
                case "--izlaz":
                    izlaz = vrednost;
                    break;
                case "--oznaka":
                    oznaka = vrednost;
                    break;
                default:
                    greska = $"Nepoznata opcija: {naziv}";
                    return false;
            }
        }

        if (scenario == Scenario.Svezina && string.IsNullOrEmpty(lozinka))
        {
            greska = "Scenario svezina trazi admin lozinku (--lozinka ili env LOADTEST_ADMIN_PASSWORD).";
            return false;
        }

        options = new Options(url, zahtevi, paralelizam, scenario, korisnik, lozinka, izlaz, oznaka);
        return true;
    }
}
