using Application.Common;
using Domain;
using FluentValidation;
using Infrastructure;
using MediatR;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using RestWebApi.ErrorHandling;

var builder = WebApplication.CreateBuilder(args);

// Connection string se cita iz konfiguracije (ConnectionStrings:Bioskop).
// Lozinka je u user-secrets, ne u git-u (dotnet user-secrets set "ConnectionStrings:Bioskop" "..." --project RestWebApi).
var connectionString = builder.Configuration.GetConnectionString("Bioskop")
    ?? throw new InvalidOperationException("Nedostaje ConnectionStrings:Bioskop (postaviti u user-secrets).");

// DbContext je Scoped (jedan po HTTP zahtevu) – AddDbContext to radi podrazumevano.
builder.Services.AddDbContext<BioskopContext>(options => options.UseSqlServer(connectionString));

builder.Services.AddIdentityCore<Korisnik>(c =>
{
    c.Password.RequireDigit = false;
    c.Password.RequireNonAlphanumeric = false;
    c.Password.RequireUppercase = false;
    c.User.RequireUniqueEmail = true;
}).AddRoles<IdentityRole>()
.AddEntityFrameworkStores<BioskopContext>();

builder.Services.AddValidatorsFromAssemblyContaining(typeof(ValidationBehavior<,>));

builder.Services.AddMediatR(conf =>
{
    conf.RegisterServicesFromAssemblyContaining(typeof(ValidationBehavior<,>));
    conf.AddBehavior(typeof(IPipelineBehavior<,>), typeof(ValidationBehavior<,>));
});

builder.Services.AddExceptionHandler<GlobalExceptionHandler>();
builder.Services.AddProblemDetails();

builder.Services.AddControllers();
builder.Services.AddOpenApi();

var app = builder.Build();

// Pocetni podaci: uloge, admin nalog i deterministicki podaci bioskopa
using (var scope = app.Services.CreateScope())
{
    var context = scope.ServiceProvider.GetRequiredService<BioskopContext>();
    var userManager = scope.ServiceProvider.GetRequiredService<UserManager<Korisnik>>();
    var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();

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

    await BioskopSeed.SeedAsync(context);
}

app.UseExceptionHandler();
app.UseStatusCodePages();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();
app.UseAuthorization();

app.MapControllers();

app.Run();
