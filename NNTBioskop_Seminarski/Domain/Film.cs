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

        // M:N Film – Zanr (implicitna spojna tabela FilmZanr)
        public List<Zanr> Zanrovi { get; set; } = [];

        // M:N Film – Glumac sa dodatnim podatkom (eksplicitni entitet Uloga)
        public List<Uloga> Uloge { get; set; } = [];
        public List<Glumac> Glumci { get; set; } = [];

        // 1:N Film – Projekcija
        public List<Projekcija> Projekcije { get; set; } = [];
    }
}
