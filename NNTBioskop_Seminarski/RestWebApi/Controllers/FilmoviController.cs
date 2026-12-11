using Application.Filmovi.Queries;
using MediatR;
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

        [HttpGet("na-repertoaru")]
        public async Task<IActionResult> GetRepertoar(CancellationToken cancellationToken)
        {
            return Ok(await sender.Send(new GetRepertoarQuery(), cancellationToken));
        }

        [HttpGet("{id:int}")]
        public async Task<IActionResult> GetById([FromRoute] int id, CancellationToken cancellationToken)
        {
            return Ok(await sender.Send(new GetFilmByIdQuery { Id = id }, cancellationToken));
        }
    }
}
