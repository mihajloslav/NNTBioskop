using Application.Filmovi.Commands;
using Application.Filmovi.Queries;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace RestWebApi.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class FilmoviController : ControllerBase
    {
        private readonly ISender sender;

        public FilmoviController(ISender sender)
        {
            this.sender = sender;
        }

        [AllowAnonymous]
        [HttpGet("na-repertoaru")]
        public async Task<IActionResult> GetRepertoar(CancellationToken cancellationToken)
        {
            return Ok(await sender.Send(new GetRepertoarQuery(), cancellationToken));
        }

        [AllowAnonymous]
        [HttpGet("{id:int}")]
        public async Task<IActionResult> GetById([FromRoute] int id, CancellationToken cancellationToken)
        {
            return Ok(await sender.Send(new GetFilmByIdQuery { Id = id }, cancellationToken));
        }

        [Authorize(Roles = "Admin")]
        [HttpPost]
        public async Task<IActionResult> Create([FromBody] CreateFilmCommand command, CancellationToken cancellationToken)
        {
            var id = await sender.Send(command, cancellationToken);
            return CreatedAtAction(nameof(GetById), new { id }, new { id });
        }

        [Authorize(Roles = "Admin")]
        [HttpPut("{id:int}")]
        public async Task<IActionResult> Update([FromRoute] int id, [FromBody] UpdateFilmCommand command, CancellationToken cancellationToken)
        {
            command.Id = id;
            await sender.Send(command, cancellationToken);
            return NoContent();
        }

        [Authorize(Roles = "Admin")]
        [HttpDelete("{id:int}")]
        public async Task<IActionResult> Delete([FromRoute] int id, CancellationToken cancellationToken)
        {
            await sender.Send(new DeleteFilmCommand { Id = id }, cancellationToken);
            return NoContent();
        }

        [Authorize(Roles = "Admin")]
        [HttpPost("{id:int}/uloge")]
        public async Task<IActionResult> DodajUlogu([FromRoute] int id, [FromBody] DodajUloguCommand command, CancellationToken cancellationToken)
        {
            command.FilmId = id;
            await sender.Send(command, cancellationToken);
            return NoContent();
        }
    }
}
