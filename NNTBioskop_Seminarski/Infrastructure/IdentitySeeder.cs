using Domain;
using Microsoft.AspNetCore.Identity;

namespace Infrastructure
{
    public static class IdentitySeeder
    {
        public static async Task SeedAsync(UserManager<Korisnik> userManager, RoleManager<IdentityRole> roleManager)
        {
            foreach (var uloga in new[] { "Admin", "Korisnik" })
            {
                if (!await roleManager.RoleExistsAsync(uloga))
                {
                    await roleManager.CreateAsync(new IdentityRole(uloga));
                }
            }

            if (await userManager.FindByNameAsync("admin") is null)
            {
                var admin = new Korisnik
                {
                    Ime = "Admin",
                    Prezime = "Bioskop",
                    Email = "admin@bioskop.rs",
                    UserName = "admin"
                };
                await userManager.CreateAsync(admin, "admin123");
                await userManager.AddToRoleAsync(admin, "Admin");
            }
        }
    }
}
