using HappyHome.Api.Services;
using HappyHome.Core.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HappyHome.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/[controller]")]
public class KlientController(IKlientService klientService) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IEnumerable<Klient>>> GetAlla()
        => Ok(await klientService.HämtaAlla());

    [HttpGet("{id:int}")]
    public async Task<ActionResult<Klient>> GetEn(int id)
    {
        var klient = await klientService.HämtaEn(id);
        return klient is null ? NotFound() : Ok(klient);
    }

    [HttpPost]
    public async Task<ActionResult<Klient>> Skapa(Klient klient)
    {
        var skapad = await klientService.Skapa(klient);
        return CreatedAtAction(nameof(GetEn), new { id = skapad.Id }, skapad);
    }
}
