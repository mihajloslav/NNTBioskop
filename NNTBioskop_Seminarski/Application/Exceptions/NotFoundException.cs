namespace Application.Exceptions
{
    public class NotFoundException : Exception
    {
        public string Entitet { get; }
        public object Kljuc { get; }

        public NotFoundException(string entitet, object kljuc)
            : base($"{entitet} sa id {kljuc} ne postoji!")
        {
            Entitet = entitet;
            Kljuc = kljuc;
        }
    }
}
