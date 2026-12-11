namespace Domain
{
    public class Sala
    {
        public int Id { get; set; }
        public string Naziv { get; set; } = string.Empty;

        public List<Sediste> Sedista { get; set; } = [];
        public List<Projekcija> Projekcije { get; set; } = [];
    }
}
