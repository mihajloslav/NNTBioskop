using Application.Zanrovi.Commands;
using Application.Zanrovi.Queries;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace RestWebApi.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class ZanroviController : ControllerBase
    {
        private readonly ISender sender;

        public ZanroviController(ISender sender)
        {
            this.sender = sender;
        }

        [HttpGet]
        public async Task<IActionResult> GetAll(CancellationToken cancellationToken)
        {
            return Ok(await sender.Send(new GetZanroviQuery(), cancellationToken));
        }

        [HttpPost]
        public async Task<IActionResult> Create([FromBody] CreateZanrCommand command, CancellationToken cancellationToken)
        {
            var id = await sender.Send(command, cancellationToken);
            return CreatedAtAction(nameof(GetAll), new { }, new { id });
        }
    }
}
