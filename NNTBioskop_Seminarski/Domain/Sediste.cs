namespace Domain
{
    public class Sediste
    {
        public int Id { get; set; }
        public int SalaId { get; set; }
        public Sala Sala { get; set; } = null!;
        public int Red { get; set; }
        public int Broj { get; set; }
    }
}
