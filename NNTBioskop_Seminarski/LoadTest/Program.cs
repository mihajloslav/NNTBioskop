using LoadTest;

if (args.Any(a => a is "-h" or "--help" or "/?"))
{
    Console.WriteLine(Options.Upotreba);
    return 0;
}

if (!Options.TryParse(args, out var opcije, out var greska))
{
    Console.Error.WriteLine($"Greska: {greska}");
    Console.Error.WriteLine();
    Console.Error.WriteLine(Options.Upotreba);
    return 2;
}

var izlaz = opcije.Izlaz ?? CsvIzvoz.NadjiPodrazumevanuPutanju();
if (izlaz is null)
{
    Console.Error.WriteLine("Greska: folder docs/ nije pronadjen, zadaj --izlaz.");
    return 2;
}

using var cts = new CancellationTokenSource();
Console.CancelKeyPress += (_, e) =>
{
    e.Cancel = true;
    cts.Cancel();
};

using var http = new HttpClient
{
    BaseAddress = new Uri(opcije.Url + "/"),
    Timeout = TimeSpan.FromSeconds(30)
};
var api = new ApiClient(http);

try
{
    Console.WriteLine($"Scenario: {opcije.Scenario.ToString().ToLowerInvariant()}, URL: {opcije.Url}");

    var rezultat = opcije.Scenario switch
    {
        Scenario.Opterecenje => await Scenariji.OpterecenjeAsync(api, opcije, cts.Token),
        Scenario.Svezina => await Scenariji.SvezinaAsync(api, opcije, cts.Token),
        _ => await Scenariji.StampedeAsync(api, opcije, cts.Token)
    };

    await CsvIzvoz.DodajAsync(izlaz, rezultat, cts.Token);
    Console.WriteLine($"CSV: {izlaz}");

    return rezultat.Neuspesnih > 0 ? 1 : 0;
}
catch (OperationCanceledException)
{
    Console.Error.WriteLine("Prekinuto.");
    return 130;
}
catch (HttpRequestException e)
{
    Console.Error.WriteLine($"API nije dostupan na {opcije.Url}: {e.Message}");
    return 3;
}
catch (InvalidOperationException e)
{
    Console.Error.WriteLine($"Greska: {e.Message}");
    return 3;
}
