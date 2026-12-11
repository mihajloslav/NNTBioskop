namespace Domain
{
    public class Sala
    {
        public int Id { get; set; }
        public string Naziv { get; set; } = string.Empty;

        // 1:N Sala – Sediste
        public List<Sediste> Sedista { get; set; } = [];
        // 1:N Sala – Projekcija
        public List<Projekcija> Projekcije { get; set; } = [];
    }
}
