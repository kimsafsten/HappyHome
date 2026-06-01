using HappyHome.Api.Services;
using HappyHome.Core.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HappyHome.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/[controller]")]
public class TidsluckaController(ITidsluckaService tidsluckaService) : ControllerBase
{
    [HttpGet("lediga-dagar/{terapeutId:int}")]
    public async Task<ActionResult<IEnumerable<string>>> LedigaDagar(int terapeutId)
        => Ok(await tidsluckaService.LedigaDagar(terapeutId));

    [HttpGet("tillgangliga")]
    [HttpGet("lediga")]
    public async Task<ActionResult<IEnumerable<Tidslucka>>> Tillgangliga(
        [FromQuery] int terapeutId,
        [FromQuery] DateTime datum)
        => Ok(await tidsluckaService.Tillgängliga(terapeutId, datum));

    [HttpPost]
    [Authorize(Roles = "Admin,Terapeut")]
    public async Task<ActionResult<Tidslucka>> Skapa(Tidslucka lucka)
    {
        var result = await tidsluckaService.Skapa(lucka);
        if (result.FelTyp == ServiceFelTyp.UgiltInput) return BadRequest(result.Fel);
        return CreatedAtAction(nameof(Tillgangliga),
            new { terapeutId = result.Value!.TerapeutId, datum = result.Value.Start.Date }, result.Value);
    }

    [HttpDelete("{id:int}")]
    [Authorize(Roles = "Admin,Terapeut")]
    public async Task<IActionResult> TaBort(int id)
    {
        var result = await tidsluckaService.TaBort(id);
        return result.FelTyp switch
        {
            ServiceFelTyp.EjHittad => NotFound(),
            ServiceFelTyp.Konflikt => Conflict(result.Fel),
            _                      => NoContent()
        };
    }
}
