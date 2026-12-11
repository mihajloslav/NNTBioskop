namespace Domain
{
    // Spojni entitet M:N Film – Glumac sa dodatnim podatkom (NazivLika, GlavnaUloga)
    public class Uloga
    {
        public int FilmId { get; set; }
        public Film Film { get; set; } = null!;
        public int GlumacId { get; set; }
        public Glumac Glumac { get; set; } = null!;

        public string NazivLika { get; set; } = string.Empty;
        public bool GlavnaUloga { get; set; }
    }
}
