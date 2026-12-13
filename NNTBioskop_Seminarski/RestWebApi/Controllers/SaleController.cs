using Application.Sale.Commands;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace RestWebApi.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class SaleController : ControllerBase
    {
        private readonly ISender sender;

        public SaleController(ISender sender)
        {
            this.sender = sender;
        }

        [Authorize(Roles = "Admin")]
        [HttpPost]
        public async Task<IActionResult> Create([FromBody] CreateSalaCommand command, CancellationToken cancellationToken)
        {
            var id = await sender.Send(command, cancellationToken);
            return StatusCode(StatusCodes.Status201Created, new { id });
        }
    }
}
