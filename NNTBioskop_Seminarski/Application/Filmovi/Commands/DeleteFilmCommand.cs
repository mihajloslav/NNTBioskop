using Application.Exceptions;
using Infrastructure;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Application.Filmovi.Commands
{
    public class DeleteFilmCommand : IRequest
    {
        public int Id { get; set; }
    }

    public class DeleteFilmCommandHandler : IRequestHandler<DeleteFilmCommand>
    {
        private readonly BioskopContext context;

        public DeleteFilmCommandHandler(BioskopContext context)
        {
            this.context = context;
        }

        public async Task Handle(DeleteFilmCommand request, CancellationToken cancellationToken)
        {
            var film = await context.Filmovi
                .SingleOrDefaultAsync(f => f.Id == request.Id, cancellationToken)
                ?? throw new NotFoundException("Film", request.Id);

            var imaProjekcije = await context.Projekcije
                .AnyAsync(p => p.FilmId == request.Id, cancellationToken);
            if (imaProjekcije)
            {
                throw new ConflictException("Film ima projekcije i ne moze se obrisati.");
            }

            context.Filmovi.Remove(film);
            await context.SaveChangesAsync(cancellationToken);
        }
    }
}
