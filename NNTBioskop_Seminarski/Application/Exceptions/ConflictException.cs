namespace Application.Exceptions
{
    public class ConflictException : Exception
    {
        public ConflictException(string poruka) : base(poruka)
        {
        }
    }
}
