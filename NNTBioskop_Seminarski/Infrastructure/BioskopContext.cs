using Domain;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure
{
    public class BioskopContext : IdentityDbContext<Korisnik>
    {
        // Za razliku od vezbi (OnConfiguring sa hardkodovanim stringom), opcije stizu iz DI
        // (AddDbContext u Program.cs, connection string iz konfiguracije / user-secrets).
        public BioskopContext(DbContextOptions<BioskopContext> options) : base(options)
        {
        }

        public DbSet<Film> Filmovi { get; set; }
        public DbSet<Zanr> Zanrovi { get; set; }
        public DbSet<Glumac> Glumci { get; set; }
        public DbSet<Uloga> Uloge { get; set; }
        public DbSet<Sala> Sale { get; set; }
        public DbSet<Sediste> Sedista { get; set; }
        public DbSet<Projekcija> Projekcije { get; set; }
        public DbSet<Karta> Karte { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // ---------- Film ----------
            modelBuilder.Entity<Film>(e =>
            {
                e.ToTable("Film");
                e.Property(f => f.Naziv).HasMaxLength(200);
                e.Property(f => f.Opis).HasMaxLength(2000);
                e.HasIndex(f => f.NaRepertoaru);
            });

            // ---------- Zanr ----------
            modelBuilder.Entity<Zanr>(e =>
            {
                e.ToTable("Zanr");
                e.Property(z => z.Naziv).HasMaxLength(50);
                e.HasIndex(z => z.Naziv).IsUnique();
            });

            // M:N Film – Zanr bez dodatnog podatka: implicitna spojna tabela FilmZanr.
            // Brisanje filma brise pripadnost zanrovima; zanr se ne brise dok ima filmova.
            modelBuilder.Entity<Film>()
                .HasMany(f => f.Zanrovi)
                .WithMany(z => z.Filmovi)
                .UsingEntity<Dictionary<string, object>>(
                    "FilmZanr",
                    r => r.HasOne<Zanr>().WithMany().HasForeignKey("ZanrId").OnDelete(DeleteBehavior.Restrict),
                    l => l.HasOne<Film>().WithMany().HasForeignKey("FilmId").OnDelete(DeleteBehavior.Cascade),
                    j => j.HasKey("FilmId", "ZanrId"));

            // ---------- Glumac ----------
            modelBuilder.Entity<Glumac>(e =>
            {
                e.ToTable("Glumac");
                e.Property(g => g.Ime).HasMaxLength(50);
                e.Property(g => g.Prezime).HasMaxLength(50);
            });

            // M:N Film – Glumac sa dodatnim podatkom: eksplicitni entitet Uloga (kao ProductAttribute na vezbama).
            modelBuilder.Entity<Film>()
                .HasMany(f => f.Glumci)
                .WithMany()
                .UsingEntity<Uloga>(mb =>
                {
                    mb.ToTable("Uloga");
                    mb.HasKey(u => new { u.FilmId, u.GlumacId });
                    mb.Property(u => u.NazivLika).HasMaxLength(100);

                    mb.HasOne(u => u.Film)
                        .WithMany(f => f.Uloge)
                        .HasForeignKey(u => u.FilmId)
                        .OnDelete(DeleteBehavior.Cascade);

                    mb.HasOne(u => u.Glumac)
                        .WithMany(g => g.Uloge)
                        .HasForeignKey(u => u.GlumacId)
                        .OnDelete(DeleteBehavior.Cascade);
                });

            // ---------- Sala i Sediste (1:N) ----------
            modelBuilder.Entity<Sala>(e =>
            {
                e.ToTable("Sala");
                e.Property(s => s.Naziv).HasMaxLength(50);
                e.HasIndex(s => s.Naziv).IsUnique();
            });

            modelBuilder.Entity<Sediste>(e =>
            {
                e.ToTable("Sediste");
                e.HasOne(s => s.Sala)
                    .WithMany(s => s.Sedista)
                    .HasForeignKey(s => s.SalaId)
                    .OnDelete(DeleteBehavior.Cascade);
                e.HasIndex(s => new { s.SalaId, s.Red, s.Broj }).IsUnique();
            });

            // ---------- Projekcija (1:N sa Film i Sala) ----------
            modelBuilder.Entity<Projekcija>(e =>
            {
                e.ToTable("Projekcija");
                e.Property(p => p.CenaKarte).HasPrecision(10, 2);

                // Film i sala se ne brisu dok imaju projekcije (SPI: Restrict)
                e.HasOne(p => p.Film)
                    .WithMany(f => f.Projekcije)
                    .HasForeignKey(p => p.FilmId)
                    .OnDelete(DeleteBehavior.Restrict);

                e.HasOne(p => p.Sala)
                    .WithMany(s => s.Projekcije)
                    .HasForeignKey(p => p.SalaId)
                    .OnDelete(DeleteBehavior.Restrict);

                e.HasIndex(p => new { p.SalaId, p.Pocetak });
            });

            // ---------- Karta: M:N Projekcija – Sediste sa dodatnim podatkom ----------
            modelBuilder.Entity<Karta>(e =>
            {
                e.ToTable("Karta");
                e.Property(k => k.Cena).HasPrecision(10, 2);

                e.HasOne(k => k.Projekcija)
                    .WithMany(p => p.Karte)
                    .HasForeignKey(k => k.ProjekcijaId)
                    .OnDelete(DeleteBehavior.Restrict);

                e.HasOne(k => k.Sediste)
                    .WithMany()
                    .HasForeignKey(k => k.SedisteId)
                    .OnDelete(DeleteBehavior.Restrict);

                e.HasOne(k => k.Korisnik)
                    .WithMany(k => k.Karte)
                    .HasForeignKey(k => k.KorisnikId)
                    .OnDelete(DeleteBehavior.Restrict);

                // Jedno sediste se prodaje najvise jednom po projekciji
                e.HasIndex(k => new { k.ProjekcijaId, k.SedisteId }).IsUnique();
            });

            // ---------- Korisnik (AspNetUsers) ----------
            modelBuilder.Entity<Korisnik>(e =>
            {
                e.Property(k => k.Ime).HasMaxLength(50);
                e.Property(k => k.Prezime).HasMaxLength(50);
            });
        }
    }
}
