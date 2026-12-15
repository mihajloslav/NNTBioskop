using Application.Common;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace RestWebApi.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [AllowAnonymous]
    public class DijagnostikaController : ControllerBase
    {
        [HttpGet("db-hits")]
        public IActionResult GetDbHits()
        {
            return Ok(new { repertoar = RepertoarDbHitCounter.Read() });
        }

        [HttpPost("reset")]
        public IActionResult Reset()
        {
            RepertoarDbHitCounter.Reset();
            return Ok(new { repertoar = RepertoarDbHitCounter.Read() });
        }
    }
}
