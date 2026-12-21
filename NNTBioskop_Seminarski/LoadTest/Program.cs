// Top-level statements: nema Main, args su argumenti komandne linije (npr. "opterecenje 10").

using System.Diagnostics;
using System.Net.Http.Headers;
using System.Net.Http.Json;

// Adresa API-ja mora da se poklapa sa applicationUrl u RestWebApi/Properties/launchSettings.json.
const string url = "http://localhost:5226/";
const string repertoar = "api/filmovi/na-repertoaru";

if (args.Length == 0)
{
    Console.WriteLine("Upotreba:");
    Console.WriteLine("  opterecenje [paralelizam]   1000 GET zahteva (podrazumevano 1 istovremeno)");
    Console.WriteLine("  svezina <lozinka admina>    PUT filma pa odmah GET, 10 puta");
    Console.WriteLine("  stampede                    20 istovremenih GET zahteva");
    return;
}

// Jedan HttpClient za ceo program, pa posle pišemo samo relativne putanje.
using var http = new HttpClient { BaseAddress = new Uri(url) };

switch (args[0])
{
    case "opterecenje":
        await Opterecenje(args.Length > 1 ? int.Parse(args[1]) : 1);
        break;
    case "svezina":
        await Svezina(args[1]);
        break;
    case "stampede":
        await Stampede();
        break;
    default:
        Console.WriteLine($"Nepoznat scenario: {args[0]}");
        break;
}

// Čita brojač odlazaka u bazu za upit repertoara.
async Task<long> Brojac() => (await http.GetFromJsonAsync<Brojac>("api/dijagnostika/db-hits"))!.Repertoar;

// Šalje jedan GET repertoara i vraća trajanje u ms.
async Task<double> Get()
{
    var start = Stopwatch.GetTimestamp();
    using var response = await http.GetAsync(repertoar);
    // Čitamo celo telo da bi se merio i prenos JSON-a, ne samo zaglavlja.
    await response.Content.ReadAsByteArrayAsync();
    response.EnsureSuccessStatusCode();
    return Stopwatch.GetElapsedTime(start).TotalMilliseconds;
}

// Šalje "ukupno" GET zahteva, najviše "paralelizam" istovremeno, i vraća njihova trajanja.
async Task<double[]> Posalji(int ukupno, int paralelizam)
{
    var trajanja = new double[ukupno];

    var sledeci = -1;

    // Svaki radnik atomski (Interlocked) uzima sledeći redni broj zahteva dok ih ima.
    var radnici = Enumerable.Range(0, paralelizam).Select(_ => Task.Run(async () =>
    {
        int i;
        while ((i = Interlocked.Increment(ref sledeci)) < ukupno)
        {
            trajanja[i] = await Get();
        }
    }));

    await Task.WhenAll(radnici);
    return trajanja;
}

// T1 / T2 – 50 zahteva zagrevanja pa 1000 merenih.
async Task Opterecenje(int paralelizam)
{
    await http.PostAsync("api/dijagnostika/reset", null);

    // Zagrevanje (JIT, konekcije, prvo punjenje keša) ne ulazi u statistiku.
    await Posalji(50, paralelizam);

    var posleZagrevanja = await Brojac();

    var start = Stopwatch.GetTimestamp();
    var trajanja = await Posalji(1000, paralelizam);
    var ukupno = Stopwatch.GetElapsedTime(start).TotalSeconds;

    Array.Sort(trajanja);

    Console.WriteLine($"Paralelizam: {paralelizam}");
    Console.WriteLine($"Prosek: {trajanja.Average():F2} ms");
    Console.WriteLine($"p50:    {trajanja[499]:F2} ms");
    Console.WriteLine($"p95:    {trajanja[949]:F2} ms");
    Console.WriteLine($"Max:    {trajanja[^1]:F2} ms");
    Console.WriteLine($"req/s:  {1000 / ukupno:F1}");

    var ukupnoBaza = await Brojac();
    Console.WriteLine($"Odlazaka u bazu: {ukupnoBaza - posleZagrevanja} u merenju + {posleZagrevanja} u zagrevanju = {ukupnoBaza} ukupno");
}

// T3 – da li GET odmah posle PUT-a vraća novu vrednost.
async Task Svezina(string lozinka)
{
    await http.PostAsync("api/dijagnostika/reset", null);

    // PUT filma traži ulogu Admin, pa se prvo prijavljujemo.
    var login = await http.PostAsJsonAsync("api/auth/login", new { userName = "admin", password = lozinka });
    login.EnsureSuccessStatusCode();

    var token = (await login.Content.ReadFromJsonAsync<TokenOdgovor>())!.Token;

    http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

    var film = (await http.GetFromJsonAsync<Film>("api/filmovi/1"))!;

    // GET filma vraća nazive žanrova, a PUT traži njihove Id-jeve.
    var zanrovi = (await http.GetFromJsonAsync<List<Zanr>>("api/zanrovi"))!;
    var zanrIds = film.Zanrovi!.Select(n => zanrovi.First(z => z.Naziv == n).Id).ToList();

    // Menja samo naziv filma, ostala polja šalje nepromenjena.
    async Task Izmeni(string naziv)
    {
        var telo = new { naziv, film.Opis, film.TrajanjeMin, film.GodinaIzdanja, film.StarosnaGranica, film.NaRepertoaru, zanrIds };
        (await http.PutAsJsonAsync("api/filmovi/1", telo)).EnsureSuccessStatusCode();
    }

    var zastarelo = 0;
    try
    {
        for (var i = 1; i <= 10; i++)
        {
            await Get();

            var noviNaziv = $"{film.Naziv} [svezina {i}]";
            await Izmeni(noviNaziv);

            var filmovi = await http.GetFromJsonAsync<List<Film>>(repertoar);
            var stiglo = filmovi!.First(f => f.Id == 1).Naziv;

            if (stiglo != noviNaziv)
            {
                zastarelo++;
            }
        }
    }
    finally
    {
        // Vraćamo originalni naziv da baza ostane ista za sledeće merenje.
        await Izmeni(film.Naziv);
    }

    Console.WriteLine($"Stara vrednost: {zastarelo} od 10");
    Console.WriteLine($"Nova vrednost:  {10 - zastarelo} od 10");
    Console.WriteLine($"Odlazaka u bazu: {await Brojac()}");
}

// T4 – 20 GET zahteva u istom trenutku na prazan keš.
async Task Stampede()
{
    // Unapred otvaramo ~20 konekcija pozivom brojača, a keš repertoara ostaje prazan.
    await Task.WhenAll(Enumerable.Range(0, 20).Select(_ => Brojac()));
    await http.PostAsync("api/dijagnostika/reset", null);

    // TaskCompletionSource je "startni pištolj": svih 20 zadataka čeka isti signal.
    var pocetak = new TaskCompletionSource();
    var zadaci = Enumerable.Range(0, 20).Select(_ => Task.Run(async () =>
    {
        await pocetak.Task;
        await Get();
    })).ToArray();

    pocetak.SetResult();
    await Task.WhenAll(zadaci);

    Console.WriteLine($"Odlazaka u bazu: {await Brojac()}");
}

// LoadTest ne referencira Application, pa ima svoje kopije DTO-ova.
record Brojac(long Repertoar);
record TokenOdgovor(string Token);
record Zanr(int Id, string Naziv);
record Film(int Id, string Naziv, string? Opis, int TrajanjeMin, int GodinaIzdanja, int StarosnaGranica, bool NaRepertoaru, List<string>? Zanrovi);
