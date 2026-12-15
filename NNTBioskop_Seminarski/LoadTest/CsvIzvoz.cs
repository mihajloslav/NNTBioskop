using System.Globalization;
using System.Text;

namespace LoadTest;

public sealed record Rezultat(
    Scenario Scenario,
    string Oznaka,
    string Url,
    int Zahtevi,
    int Paralelizam,
    int Uspesnih,
    int Neuspesnih,
    double TrajanjeMs,
    Statistika? Statistika,
    double? ReqPerSec,
    long? DbZagrevanje,
    long DbMerenje,
    int? Zastarelih);

public static class CsvIzvoz
{
    private const string Zaglavlje =
        "vreme_utc,oznaka,scenario,url,zahtevi,paralelizam,zagrevanje,uspesnih,neuspesnih,trajanje_ms,prosek_ms,p50_ms,p95_ms,max_ms,req_s,db_zagrevanje,db_merenje,zastarelih";

    public static string? NadjiPodrazumevanuPutanju()
    {
        var folder = new DirectoryInfo(Directory.GetCurrentDirectory());
        while (folder is not null)
        {
            if (Directory.Exists(Path.Combine(folder.FullName, "docs")))
            {
                return Path.Combine(folder.FullName, "docs", "rezultati", "loadtest.csv");
            }
            folder = folder.Parent;
        }
        return null;
    }

    public static async Task DodajAsync(string putanja, Rezultat r, CancellationToken ct)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(putanja))!);
        var postoji = File.Exists(putanja);

        var inv = CultureInfo.InvariantCulture;
        string F(double? v, string format = "F2") => v?.ToString(format, inv) ?? string.Empty;
        string N(object? v) => Convert.ToString(v, inv) ?? string.Empty;

        var s = r.Statistika;
        var zagrevanje = r.Scenario == Scenario.Opterecenje ? Options.Zagrevanje : 0;
        var polja = new[]
        {
            DateTime.UtcNow.ToString("yyyy-MM-ddTHH:mm:ssZ", inv),
            Escape(r.Oznaka),
            r.Scenario.ToString().ToLowerInvariant(),
            Escape(r.Url),
            N(r.Zahtevi),
            N(r.Paralelizam),
            N(zagrevanje),
            N(r.Uspesnih),
            N(r.Neuspesnih),
            F(r.TrajanjeMs, "F1"),
            F(s?.Prosek),
            F(s?.P50),
            F(s?.P95),
            F(s?.Max),
            F(r.ReqPerSec, "F1"),
            N(r.DbZagrevanje),
            N(r.DbMerenje),
            N(r.Zastarelih)
        };

        var sb = new StringBuilder();
        if (!postoji)
        {
            sb.AppendLine(Zaglavlje);
        }
        sb.AppendLine(string.Join(',', polja));
        await File.AppendAllTextAsync(putanja, sb.ToString(), ct);
    }

    private static string Escape(string v) =>
        v.Contains(',') || v.Contains('"') ? $"\"{v.Replace("\"", "\"\"")}\"" : v;
}
