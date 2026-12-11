namespace Domain
{
    public class Film
    {
        public int Id { get; set; }
        public string Naziv { get; set; } = string.Empty;
        public string? Opis { get; set; }
        public int TrajanjeMin { get; set; }
        public int GodinaIzdanja { get; set; }
        public int StarosnaGranica { get; set; }
        public bool NaRepertoaru { get; set; }
        public DateTime DatumIzmene { get; set; }

        public List<Zanr> Zanrovi { get; set; } = [];

        public List<Uloga> Uloge { get; set; } = [];
        public List<Glumac> Glumci { get; set; } = [];

        public List<Projekcija> Projekcije { get; set; } = [];
    }
}
