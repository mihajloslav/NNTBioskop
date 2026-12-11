using Application.Exceptions;
using Infrastructure;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Application.Filmovi.Queries
{
    public class GetFilmByIdQuery : IRequest<FilmDetaljiDto>
    {
        public int Id { get; set; }
    }

    public class GetFilmByIdQueryHandler : IRequestHandler<GetFilmByIdQuery, FilmDetaljiDto>
    {
        private readonly BioskopContext context;

        public GetFilmByIdQueryHandler(BioskopContext context)
        {
            this.context = context;
        }

        public async Task<FilmDetaljiDto> Handle(GetFilmByIdQuery request, CancellationToken cancellationToken)
        {
            var film = await context.Filmovi
                .AsNoTracking()
                .Where(f => f.Id == request.Id)
                .Select(f => new FilmDetaljiDto(
                    f.Id,
                    f.Naziv,
                    f.Opis,
                    f.TrajanjeMin,
                    f.GodinaIzdanja,
                    f.StarosnaGranica,
                    f.NaRepertoaru,
                    f.DatumIzmene,
                    f.Zanrovi.Select(z => z.Naziv).OrderBy(n => n).ToList(),
                    f.Uloge
                        .OrderByDescending(u => u.GlavnaUloga)
                        .Select(u => new UlogaDto(u.GlumacId, u.Glumac.Ime + " " + u.Glumac.Prezime, u.NazivLika, u.GlavnaUloga))
                        .ToList()))
                .SingleOrDefaultAsync(cancellationToken);

            return film ?? throw new NotFoundException("Film", request.Id);
        }
    }
}
