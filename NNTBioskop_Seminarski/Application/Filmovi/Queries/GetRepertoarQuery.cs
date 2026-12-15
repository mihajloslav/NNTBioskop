using Application.Common;
using Infrastructure;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Application.Filmovi.Queries
{
    public class GetRepertoarQuery : IRequest<List<FilmRepertoarDto>>
    {
    }

    public class GetRepertoarQueryHandler : IRequestHandler<GetRepertoarQuery, List<FilmRepertoarDto>>
    {
        private readonly BioskopContext context;

        public GetRepertoarQueryHandler(BioskopContext context)
        {
            this.context = context;
        }

        public async Task<List<FilmRepertoarDto>> Handle(GetRepertoarQuery request, CancellationToken cancellationToken)
        {
            var od = DateTime.Now;
            var kraj = od.AddDays(7);

            RepertoarDbHitCounter.Increment();

            return await context.Filmovi
                .AsNoTracking()
                .Where(f => f.NaRepertoaru)
                .OrderBy(f => f.Naziv)
                .Select(f => new FilmRepertoarDto(
                    f.Id,
                    f.Naziv,
                    f.Opis,
                    f.TrajanjeMin,
                    f.GodinaIzdanja,
                    f.StarosnaGranica,
                    f.Zanrovi.Select(z => z.Naziv).OrderBy(n => n).ToList(),
                    f.Uloge.Where(u => u.GlavnaUloga)
                        .Select(u => u.Glumac.Ime + " " + u.Glumac.Prezime)
                        .ToList(),
                    f.Projekcije
                        .Where(p => p.Pocetak >= od && p.Pocetak < kraj)
                        .OrderBy(p => p.Pocetak)
                        .Select(p => new ProjekcijaDto(p.Id, p.Sala.Naziv, p.Pocetak, p.CenaKarte))
                        .ToList()))
                .ToListAsync(cancellationToken);
        }
    }
}
