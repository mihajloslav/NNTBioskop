namespace LoadTest;

public sealed record Statistika(int Uzorak, double Prosek, double P50, double P95, double Max)
{
    public static Statistika Izracunaj(IReadOnlyList<double> trajanjaMs)
    {
        if (trajanjaMs.Count == 0)
        {
            return new Statistika(0, 0, 0, 0, 0);
        }

        var sortirano = trajanjaMs.OrderBy(x => x).ToArray();
        return new Statistika(sortirano.Length, sortirano.Average(), Percentil(sortirano, 50), Percentil(sortirano, 95), sortirano[^1]);
    }

    private static double Percentil(double[] sortirano, double p)
    {
        var rang = (int)Math.Ceiling(p / 100.0 * sortirano.Length);
        return sortirano[Math.Clamp(rang, 1, sortirano.Length) - 1];
    }
}
