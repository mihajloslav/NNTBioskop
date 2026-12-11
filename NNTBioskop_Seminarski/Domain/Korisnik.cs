using Microsoft.AspNetCore.Identity;

namespace Domain
{
    public class Korisnik : IdentityUser
    {
        public string Ime { get; set; } = string.Empty;
        public string Prezime { get; set; } = string.Empty;

        public List<Karta> Karte { get; set; } = [];
    }
}
