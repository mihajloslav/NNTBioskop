using System.Diagnostics;
using System.Net;

namespace LoadTest;

public static class Scenariji
{
    public static async Task<Rezultat> OpterecenjeAsync(ApiClient api, Options o, CancellationToken ct)
    {
        await api.ResetBrojacAsync(ct);

        Console.WriteLine($"Zagrevanje: {Options.Zagrevanje} zahteva (ne ulaze u statistiku)...");
        await PosaljiAsync(api, Options.Zagrevanje, o.Paralelizam, ct);

        var dbPosleZagrevanja = await api.GetBrojacAsync(ct);

        Console.WriteLine($"Merenje: {o.Zahtevi} zahteva, paralelizam {o.Paralelizam}...");
        var start = Stopwatch.GetTimestamp();
        var odgovori = await PosaljiAsync(api, o.Zahtevi, o.Paralelizam, ct);
        var trajanje = Stopwatch.GetElapsedTime(start).TotalMilliseconds;

        var dbPosle = await api.GetBrojacAsync(ct);

        var uspesni = odgovori.Where(x => x.Status == HttpStatusCode.OK).Select(x => x.TrajanjeMs).ToList();
        var neuspesnih = odgovori.Length - uspesni.Count;
        var stat = Statistika.Izracunaj(uspesni);
        var reqPerSec = odgovori.Length / (trajanje / 1000.0);

        Console.WriteLine();
        Console.WriteLine($"Uspesnih:        {uspesni.Count}");
        Console.WriteLine($"Neuspesnih:      {neuspesnih}");
        if (neuspesnih > 0)
        {
            var poStatusu = odgovori
                .Where(x => x.Status != HttpStatusCode.OK)
                .GroupBy(x => x.Status == 0 ? "greska veze/timeout" : ((int)x.Status).ToString())
                .Select(g => $"{g.Key} x{g.Count()}");
            Console.WriteLine($"  po statusu:    {string.Join(", ", poStatusu)}");
        }
        Console.WriteLine($"Trajanje:        {trajanje:F1} ms");
        Console.WriteLine($"Prosek:          {stat.Prosek:F2} ms");
        Console.WriteLine($"p50:             {stat.P50:F2} ms");
        Console.WriteLine($"p95:             {stat.P95:F2} ms");
        Console.WriteLine($"Max:             {stat.Max:F2} ms");
        Console.WriteLine($"Req/s:           {reqPerSec:F1}");
        Console.WriteLine($"Odlazaka u bazu: zagrevanje {dbPosleZagrevanja}, merenje {dbPosle - dbPosleZagrevanja}, ukupno {dbPosle}");
        if (stat.Uzorak < 20)
        {
            Console.WriteLine("Upozorenje: p95 je nepouzdan za manje od 20 uspesnih zahteva.");
        }

        return new Rezultat(
            Scenario.Opterecenje, o.Oznaka, o.Url, o.Zahtevi, o.Paralelizam,
            uspesni.Count, neuspesnih, trajanje, stat, reqPerSec,
            dbPosleZagrevanja, dbPosle - dbPosleZagrevanja, null);
    }

    public static async Task<Rezultat> SvezinaAsync(ApiClient api, Options o, CancellationToken ct)
    {
        await api.ResetBrojacAsync(ct);
        var token = await api.LoginAsync(o.Korisnik, o.Lozinka!, ct);

        var repertoar = await api.GetRepertoarListaAsync(ct);
        if (repertoar.Count == 0)
        {
            throw new InvalidOperationException("Repertoar je prazan, nema filma za test.");
        }

        var id = repertoar.OrderBy(f => f.Id).First().Id;
        var original = await api.GetFilmAsync(id, ct) ?? throw new InvalidOperationException($"Film {id} ne postoji.");
        var zanrovi = await api.GetZanroviAsync(ct);
        var zanrIds = original.Zanrovi
            .Select(naziv => zanrovi.FirstOrDefault(z => z.Naziv == naziv)?.Id
                ?? throw new InvalidOperationException($"Zanr '{naziv}' nije pronadjen."))
            .ToList();

        var izvorniNaziv = original.Naziv;
        var izvorno = new UpdateFilmBody(
            original.Naziv, original.Opis, original.TrajanjeMin, original.GodinaIzdanja,
            original.StarosnaGranica, original.NaRepertoaru, zanrIds);

        Console.WriteLine($"Film {id}: \"{izvorniNaziv}\"");

        var zastarelih = 0;
        var neuspesnih = 0;
        var uspesnih = 0;
        var start = Stopwatch.GetTimestamp();

        try
        {
            for (var i = 1; i <= Options.SvezinaIteracije; i++)
            {
                await api.GetRepertoarListaAsync(ct);

                var noviNaziv = $"{izvorniNaziv} [svezina {i}]";
                var status = await api.UpdateFilmAsync(id, izvorno with { Naziv = noviNaziv }, token, ct);
                if (status != HttpStatusCode.NoContent)
                {
                    neuspesnih++;
                    Console.WriteLine($"  #{i}: PUT vratio {(int)status}, ocekivano 204");
                    continue;
                }

                var posle = await api.GetRepertoarListaAsync(ct);
                var naziv = posle.FirstOrDefault(f => f.Id == id)?.Naziv;
                var zastarelo = naziv != noviNaziv;
                uspesnih++;
                if (zastarelo)
                {
                    zastarelih++;
                }
                Console.WriteLine($"  #{i}: {(zastarelo ? "ZASTARELO" : "sveze")} (GET vratio \"{naziv}\")");
            }
        }
        finally
        {
            var status = await api.UpdateFilmAsync(id, izvorno, token, CancellationToken.None);
            Console.WriteLine(status == HttpStatusCode.NoContent
                ? "Film vracen u prvobitno stanje."
                : $"UPOZORENJE: vracanje filma nije uspelo (HTTP {(int)status}), film {id} treba rucno vratiti na \"{izvorniNaziv}\".");
        }

        var trajanje = Stopwatch.GetElapsedTime(start).TotalMilliseconds;
        var db = await api.GetBrojacAsync(ct);

        Console.WriteLine();
        Console.WriteLine($"Iteracija: {Options.SvezinaIteracije}, uspesnih PUT: {uspesnih}, neuspesnih PUT: {neuspesnih}");
        Console.WriteLine($"Zastarelih odgovora: {zastarelih}");
        Console.WriteLine($"Odlazaka u bazu: {db}");

        return new Rezultat(
            Scenario.Svezina, o.Oznaka, o.Url, Options.SvezinaIteracije, 1,
            uspesnih, neuspesnih, trajanje, null, null, null, db, zastarelih);
    }

    public static async Task<Rezultat> StampedeAsync(ApiClient api, Options o, CancellationToken ct)
    {
        var n = Options.StampedeZahtevi;

        Console.WriteLine($"Priprema {n} konekcija...");
        await Task.WhenAll(Enumerable.Range(0, n).Select(_ => api.GetBrojacAsync(ct)));
        await api.ResetBrojacAsync(ct);

        var start = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var spremni = 0;
        var sviSpremni = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

        var zadaci = Enumerable.Range(0, n).Select(_ => Task.Run(async () =>
        {
            if (Interlocked.Increment(ref spremni) == n)
            {
                sviSpremni.SetResult();
            }
            await start.Task;
            return await api.GetRepertoarAsync(ct);
        }, ct)).ToArray();

        await sviSpremni.Task;
        var sat = Stopwatch.GetTimestamp();
        start.SetResult();
        var odgovori = await Task.WhenAll(zadaci);
        var trajanje = Stopwatch.GetElapsedTime(sat).TotalMilliseconds;

        var db = await api.GetBrojacAsync(ct);
        var uspesni = odgovori.Where(x => x.Status == HttpStatusCode.OK).Select(x => x.TrajanjeMs).ToList();
        var stat = Statistika.Izracunaj(uspesni);

        Console.WriteLine();
        Console.WriteLine($"Zahteva: {n}, uspesnih: {uspesni.Count}, neuspesnih: {n - uspesni.Count}");
        Console.WriteLine($"Trajanje (do poslednjeg odgovora): {trajanje:F1} ms");
        Console.WriteLine($"Pojedinacno: prosek {stat.Prosek:F2} ms, max {stat.Max:F2} ms");
        Console.WriteLine($"Odlazaka u bazu: {db}");

        return new Rezultat(
            Scenario.Stampede, o.Oznaka, o.Url, n, n,
            uspesni.Count, n - uspesni.Count, trajanje, stat, null, null, db, null);
    }

    private static async Task<Odgovor[]> PosaljiAsync(ApiClient api, int ukupno, int paralelizam, CancellationToken ct)
    {
        var rezultati = new Odgovor[ukupno];
        var sledeci = -1;

        var radnici = Enumerable.Range(0, Math.Min(paralelizam, ukupno)).Select(_ => Task.Run(async () =>
        {
            while (true)
            {
                var i = Interlocked.Increment(ref sledeci);
                if (i >= ukupno)
                {
                    return;
                }
                rezultati[i] = await api.GetRepertoarAsync(ct);
            }
        }, ct));

        await Task.WhenAll(radnici);
        return rezultati;
    }
}
