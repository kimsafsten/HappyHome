using HappyHome.Api.Services;
using HappyHome.Core.Enums;
using HappyHome.Core.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HappyHome.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/[controller]")]
public class BokningController(IBokningService bokningService) : ControllerBase
{
    [HttpGet("klient/{klientId:int}")]
    public async Task<ActionResult<IEnumerable<Bokning>>> ForKlient(int klientId)
        => Ok(await bokningService.HämtaFörKlient(klientId));

    [HttpGet("terapeut/{terapeutId:int}")]
    public async Task<ActionResult<IEnumerable<Bokning>>> ForTerapeut(int terapeutId)
        => Ok(await bokningService.HämtaFörTerapeut(terapeutId));

    [HttpGet("{id:int}")]
    public async Task<ActionResult<Bokning>> GetEn(int id)
    {
        var bokning = await bokningService.HämtaEn(id);
        return bokning is null ? NotFound() : Ok(bokning);
    }

    public record NyBokningRequest(int KlientId, int TidsluckaId, TerapiTyp TerapiTyp, string AnledningTillBesok);

    [HttpPost]
    public async Task<ActionResult<Bokning>> Skapa(NyBokningRequest req)
    {
        var result = await bokningService.Skapa(
            new NyBokningInput(req.KlientId, req.TidsluckaId, req.TerapiTyp, req.AnledningTillBesok));
        return result.FelTyp switch
        {
            ServiceFelTyp.UgiltInput => BadRequest(result.Fel),
            ServiceFelTyp.Konflikt   => Conflict(result.Fel),
            _                        => CreatedAtAction(nameof(GetEn), new { id = result.Value!.Id }, result.Value)
        };
    }

    public record StatusInput(BokningStatus Status);

    [HttpPut("{id:int}/status")]
    public async Task<IActionResult> Statusandring(int id, StatusInput input)
    {
        var result = await bokningService.ÄndraStatus(id, input.Status);
        return result.FelTyp == ServiceFelTyp.EjHittad ? NotFound() : NoContent();
    }
}
