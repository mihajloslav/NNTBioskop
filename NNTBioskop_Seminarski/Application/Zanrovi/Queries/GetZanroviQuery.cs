using Infrastructure;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Application.Zanrovi.Queries
{
    public class GetZanroviQuery : IRequest<List<ZanrDto>>
    {
    }

    public class GetZanroviQueryHandler : IRequestHandler<GetZanroviQuery, List<ZanrDto>>
    {
        private readonly BioskopContext context;

        public GetZanroviQueryHandler(BioskopContext context)
        {
            this.context = context;
        }

        public async Task<List<ZanrDto>> Handle(GetZanroviQuery request, CancellationToken cancellationToken)
        {
            return await context.Zanrovi
                .AsNoTracking()
                .OrderBy(z => z.Naziv)
                .Select(z => new ZanrDto(z.Id, z.Naziv))
                .ToListAsync(cancellationToken);
        }
    }
}
