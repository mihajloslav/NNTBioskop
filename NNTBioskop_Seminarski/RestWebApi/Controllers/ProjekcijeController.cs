using Application.Projekcije.Commands;
using Application.Projekcije.Queries;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace RestWebApi.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class ProjekcijeController : ControllerBase
    {
        private readonly ISender sender;

        public ProjekcijeController(ISender sender)
        {
            this.sender = sender;
        }

        [HttpGet("{id:int}/slobodna-mesta")]
        public async Task<IActionResult> GetSlobodnaMesta([FromRoute] int id, CancellationToken cancellationToken)
        {
            return Ok(await sender.Send(new GetSlobodnaMestaQuery { ProjekcijaId = id }, cancellationToken));
        }

        [HttpPost]
        public async Task<IActionResult> Create([FromBody] CreateProjekcijaCommand command, CancellationToken cancellationToken)
        {
            var id = await sender.Send(command, cancellationToken);
            return CreatedAtAction(nameof(GetSlobodnaMesta), new { id }, new { id });
        }
    }
}
