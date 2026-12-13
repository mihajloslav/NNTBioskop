using Application.Exceptions;
using Infrastructure;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Application.Projekcije.Queries
{
    public class GetSlobodnaMestaQuery : IRequest<List<SlobodnoMestoDto>>
    {
        public int ProjekcijaId { get; set; }
    }

    public class GetSlobodnaMestaQueryHandler : IRequestHandler<GetSlobodnaMestaQuery, List<SlobodnoMestoDto>>
    {
        private readonly BioskopContext context;

        public GetSlobodnaMestaQueryHandler(BioskopContext context)
        {
            this.context = context;
        }

        public async Task<List<SlobodnoMestoDto>> Handle(GetSlobodnaMestaQuery request, CancellationToken cancellationToken)
        {
            var salaId = await context.Projekcije
                .AsNoTracking()
                .Where(p => p.Id == request.ProjekcijaId)
                .Select(p => (int?)p.SalaId)
                .FirstOrDefaultAsync(cancellationToken);
            if (salaId is null)
            {
                throw new NotFoundException("Projekcija", request.ProjekcijaId);
            }

            return await context.Sedista
                .AsNoTracking()
                .Where(s => s.SalaId == salaId
                    && !context.Karte.Any(k => k.ProjekcijaId == request.ProjekcijaId && k.SedisteId == s.Id))
                .OrderBy(s => s.Red).ThenBy(s => s.Broj)
                .Select(s => new SlobodnoMestoDto(s.Id, s.Red, s.Broj))
                .ToListAsync(cancellationToken);
        }
    }
}
