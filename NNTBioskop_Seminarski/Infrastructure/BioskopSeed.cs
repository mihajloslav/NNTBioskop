using Domain;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure
{
    // Deterministicki pocetni podaci (fiksan Random seed) – isti podaci za svako merenje (tema 7).
    // Projekcije se prave relativno u odnosu na danasnji dan, da bi repertoar uvek imao predstojece projekcije.
    public static class BioskopSeed
    {
        private static readonly string[] Zanrovi =
        [
            "Akcija", "Avantura", "Animirani", "Biografski", "Drama", "Fantastika", "Horor",
            "Komedija", "Kriminalistički", "Misterija", "Muzički", "Naučna fantastika",
            "Porodični", "Ratni", "Romantični", "Triler"
        ];

        private static readonly string[] NaziviFilmova =
        [
            "Poslednji voz za Beograd", "Senke nad Dunavom", "Leto u Kotoru", "Tajna stare tvrđave",
            "Granica", "Noć na Avali", "Zvezdana prašina", "Put kroz maglu", "Crveni kišobran",
            "Tišina pre oluje", "Kapetanova ćerka", "Mali veliki heroj", "Poslednja smena",
            "Grad bez sna", "Zaboravljena pesma", "Lovci na oblake", "Ostrvo svetionika",
            "Ponoćni ekspres", "Čuvar vremena", "Ulica lipa", "Dvanaest stolica", "Plavi talas",
            "Severni vetar", "Zlatni kavez", "Sat bez kazaljki", "Dan kada je pao sneg",
            "Robot iz komšiluka", "Pesma za kraj", "Lavirint ogledala", "Ljudi sa reke"
        ];

        private static readonly string[] Imena =
        [
            "Marko", "Ana", "Nikola", "Jelena", "Stefan", "Milica", "Luka", "Ivana", "Petar", "Teodora",
            "Vuk", "Sara", "Đorđe", "Marija", "Lazar", "Katarina", "Filip", "Nina", "Aleksa", "Tamara"
        ];

        private static readonly string[] Prezimena =
        [
            "Petrović", "Jovanović", "Nikolić", "Marković", "Đorđević", "Stojanović", "Ilić",
            "Stanković", "Pavlović", "Milošević", "Kostić", "Popović", "Živković", "Tomić", "Lukić"
        ];

        private static readonly string[] Likovi =
        [
            "Inspektor", "Doktor", "Učiteljica", "Kapetan", "Novinarka", "Pilot", "Profesor",
            "Advokatica", "Detektiv", "Kuvar", "Muzičar", "Vojnik", "Kraljica", "Lopov", "Vozač"
        ];

        private static readonly int[] StarosneGranice = [0, 7, 12, 14, 16, 18];

        public static async Task SeedAsync(BioskopContext context, CancellationToken cancellationToken = default)
        {
            if (await context.Filmovi.AnyAsync(cancellationToken))
            {
                return;
            }

            var rnd = new Random(42);
            var danas = DateTime.Today;

            var zanrovi = Zanrovi.Select(n => new Zanr { Naziv = n }).ToList();
            context.Zanrovi.AddRange(zanrovi);

            var glumci = new List<Glumac>();
            for (int i = 0; i < 60; i++)
            {
                glumci.Add(new Glumac
                {
                    Ime = Imena[rnd.Next(Imena.Length)],
                    Prezime = Prezimena[rnd.Next(Prezimena.Length)]
                });
            }
            context.Glumci.AddRange(glumci);

            var filmovi = new List<Film>();
            for (int i = 0; i < NaziviFilmova.Length; i++)
            {
                var film = new Film
                {
                    Naziv = NaziviFilmova[i],
                    Opis = $"Opis filma „{NaziviFilmova[i]}“.",
                    TrajanjeMin = rnd.Next(85, 151),
                    GodinaIzdanja = rnd.Next(2015, 2027),
                    StarosnaGranica = StarosneGranice[rnd.Next(StarosneGranice.Length)],
                    NaRepertoaru = i < 15, // prvih 15 filmova je na repertoaru
                    DatumIzmene = danas
                };

                // 3–5 razlicitih zanrova
                film.Zanrovi.AddRange(zanrovi.OrderBy(_ => rnd.Next()).Take(rnd.Next(3, 6)));

                // 3–5 razlicitih glumaca, prvi je glavna uloga
                var izabrani = glumci.OrderBy(_ => rnd.Next()).Take(rnd.Next(3, 6)).ToList();
                for (int j = 0; j < izabrani.Count; j++)
                {
                    film.Uloge.Add(new Uloga
                    {
                        Glumac = izabrani[j],
                        NazivLika = Likovi[rnd.Next(Likovi.Length)],
                        GlavnaUloga = j == 0
                    });
                }

                filmovi.Add(film);
            }
            context.Filmovi.AddRange(filmovi);

            // 3 sale razlicitih velicina (redovi x sedista u redu)
            var sale = new List<Sala>
            {
                NapraviSalu("Sala 1", 10, 12),
                NapraviSalu("Sala 2", 8, 10),
                NapraviSalu("Sala 3", 6, 8)
            };
            context.Sale.AddRange(sale);

            // Projekcije: 17 dana x 3 sale x 4 termina = 204, samo filmovi sa repertoara.
            // Termini su na 3 sata, a filmovi traju najvise 150 min, pa se projekcije u sali ne preklapaju.
            var naRepertoaru = filmovi.Where(f => f.NaRepertoaru).ToList();
            int[] termini = [13, 16, 19, 22];
            for (int dan = 1; dan <= 17; dan++)
            {
                foreach (var sala in sale)
                {
                    foreach (var sat in termini)
                    {
                        context.Projekcije.Add(new Projekcija
                        {
                            Film = naRepertoaru[rnd.Next(naRepertoaru.Count)],
                            Sala = sala,
                            Pocetak = danas.AddDays(dan).AddHours(sat),
                            CenaKarte = sat >= 19 ? 600m : 450m
                        });
                    }
                }
            }

            await context.SaveChangesAsync(cancellationToken);
        }

        private static Sala NapraviSalu(string naziv, int redova, int sedistaURedu)
        {
            var sala = new Sala { Naziv = naziv };
            for (int red = 1; red <= redova; red++)
            {
                for (int broj = 1; broj <= sedistaURedu; broj++)
                {
                    sala.Sedista.Add(new Sediste { Red = red, Broj = broj });
                }
            }
            return sala;
        }
    }
}
