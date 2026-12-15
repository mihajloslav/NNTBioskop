using Application.Karte.Commands;
using Application.Karte.Queries;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace RestWebApi.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize]
    public class KarteController : ControllerBase
    {
        private readonly ISender sender;

        public KarteController(ISender sender)
        {
            this.sender = sender;
        }

        [HttpPost]
        public async Task<IActionResult> Kupi([FromBody] KupiKartuCommand command, CancellationToken cancellationToken)
        {
            command.KorisnikId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;
            var id = await sender.Send(command, cancellationToken);
            return StatusCode(StatusCodes.Status201Created, new { id });
        }

        [HttpGet("moje")]
        public async Task<IActionResult> GetMoje(CancellationToken cancellationToken)
        {
            var korisnikId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;
            return Ok(await sender.Send(new GetMojeKarteQuery { KorisnikId = korisnikId }, cancellationToken));
        }
    }
}
