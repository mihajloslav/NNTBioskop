using Application.Glumci.Commands;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace RestWebApi.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class GlumciController : ControllerBase
    {
        private readonly ISender sender;

        public GlumciController(ISender sender)
        {
            this.sender = sender;
        }

        [Authorize(Roles = "Admin")]
        [HttpPost]
        public async Task<IActionResult> Create([FromBody] CreateGlumacCommand command, CancellationToken cancellationToken)
        {
            var id = await sender.Send(command, cancellationToken);
            return StatusCode(StatusCodes.Status201Created, new { id });
        }
    }
}
