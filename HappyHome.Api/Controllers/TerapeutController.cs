using HappyHome.Api.Services;
using HappyHome.Core.Enums;
using HappyHome.Core.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HappyHome.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/[controller]")]
public class TerapeutController(ITerapeutService terapeutService) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IEnumerable<Terapeut>>> GetAktiva()
        => Ok(await terapeutService.HämtaAktiva());

    [HttpGet("{id:int}")]
    public async Task<ActionResult<Terapeut>> GetEn(int id)
    {
        var t = await terapeutService.HämtaEn(id);
        return t is null ? NotFound() : Ok(t);
    }

    [HttpGet("specialisering/{terapiTyp}")]
    public async Task<ActionResult<IEnumerable<Terapeut>>> GetBySpecialisering(string terapiTyp)
    {
        if (!Enum.TryParse<TerapiTyp>(terapiTyp, ignoreCase: true, out var typ))
            return BadRequest($"Ogiltig terapityp: {terapiTyp}");
        return Ok(await terapeutService.HämtaBySpecialisering(typ));
    }

    [HttpPost]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult<Terapeut>> Skapa(Terapeut terapeut)
    {
        var skapad = await terapeutService.Skapa(terapeut);
        return CreatedAtAction(nameof(GetEn), new { id = skapad.Id }, skapad);
    }

    [HttpPut("{id:int}")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Uppdatera(int id, Terapeut input)
    {
        var result = await terapeutService.Uppdatera(id, input);
        return result.FelTyp == ServiceFelTyp.EjHittad ? NotFound() : NoContent();
    }

    [HttpDelete("{id:int}")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Inaktivera(int id)
    {
        var result = await terapeutService.Inaktivera(id);
        return result.FelTyp == ServiceFelTyp.EjHittad ? NotFound() : NoContent();
    }
}
