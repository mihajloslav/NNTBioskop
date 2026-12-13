namespace Application.Exceptions
{
    public class AuthException : Exception
    {
        public AuthException() : base("Pogresno korisnicko ime ili lozinka.")
        {
        }
    }
}
