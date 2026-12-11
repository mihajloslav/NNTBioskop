namespace Domain
{
    // Spojni entitet M:N Projekcija – Sediste sa dodatnim podatkom (Cena, DatumKupovine, Korisnik)
    public class Karta
    {
        public int Id { get; set; }
        public int ProjekcijaId { get; set; }
        public Projekcija Projekcija { get; set; } = null!;
        public int SedisteId { get; set; }
        public Sediste Sediste { get; set; } = null!;
        public string KorisnikId { get; set; } = string.Empty;
        public Korisnik Korisnik { get; set; } = null!;

        public decimal Cena { get; set; }
        public DateTime DatumKupovine { get; set; }
    }
}
