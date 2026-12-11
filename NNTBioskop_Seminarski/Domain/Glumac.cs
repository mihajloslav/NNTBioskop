namespace Domain
{
    public class Glumac
    {
        public int Id { get; set; }
        public string Ime { get; set; } = string.Empty;
        public string Prezime { get; set; } = string.Empty;

        public List<Uloga> Uloge { get; set; } = [];
    }
}
