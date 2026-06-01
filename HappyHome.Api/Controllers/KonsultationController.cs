using HappyHome.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HappyHome.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/konsultationer")]
public class KonsultationController(IKonsultationService konsultationService) : ControllerBase
{
    [HttpGet("{id:int}/diagnosforslag")]
    [Authorize(Roles = "Terapeut,Admin")]
    public async Task<ActionResult<IEnumerable<DiagnosForslagSvar>>> HamtaDiagnosforslag(int id)
        => Ok(await konsultationService.HämtaDiagnosförslag(id));

    [HttpPost("{id:int}/diagnosforslag")]
    [Authorize(Roles = "Terapeut,Admin")]
    public async Task<ActionResult<IEnumerable<DiagnosForslagSvar>>> SkapaDiagnosforslag(int id)
    {
        var result = await konsultationService.SkapaDiagnosförslag(id);
        return result.FelTyp == ServiceFelTyp.EjHittad ? NotFound() : Ok(result.Value);
    }
}
