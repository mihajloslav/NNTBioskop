using Infrastructure;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Application.Karte.Queries
{
    public class GetMojeKarteQuery : IRequest<List<KartaDto>>
    {
        public string KorisnikId { get; set; } = string.Empty;
    }

    public class GetMojeKarteQueryHandler : IRequestHandler<GetMojeKarteQuery, List<KartaDto>>
    {
        private readonly BioskopContext context;

        public GetMojeKarteQueryHandler(BioskopContext context)
        {
            this.context = context;
        }

        public async Task<List<KartaDto>> Handle(GetMojeKarteQuery request, CancellationToken cancellationToken)
        {
            return await context.Karte
                .AsNoTracking()
                .Where(k => k.KorisnikId == request.KorisnikId)
                .OrderBy(k => k.Projekcija.Pocetak).ThenBy(k => k.Sediste.Red).ThenBy(k => k.Sediste.Broj)
                .Select(k => new KartaDto(
                    k.Id,
                    k.Projekcija.Film.Naziv,
                    k.Projekcija.Sala.Naziv,
                    k.Sediste.Red,
                    k.Sediste.Broj,
                    k.Projekcija.Pocetak,
                    k.Cena,
                    k.DatumKupovine))
                .ToListAsync(cancellationToken);
        }
    }
}
