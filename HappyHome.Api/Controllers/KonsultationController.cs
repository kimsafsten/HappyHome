using HappyHome.Core.Interfaces;
using HappyHome.Core.Models;
using HappyHome.Infrastructure;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace HappyHome.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/konsultationer")]
public class KonsultationController : ControllerBase
{
    private readonly HappyHomeDbContext _db;
    private readonly IAiDiagnosService _aiDiagnosService;

    public KonsultationController(HappyHomeDbContext db, IAiDiagnosService aiDiagnosService)
    {
        _db = db;
        _aiDiagnosService = aiDiagnosService;
    }

    public record DiagnosForslagSvar(
        int Id,
        int KonsultationId,
        string Diagnos,
        int Sannolikhet,
        string Motivering,
        string? Rekommendation,
        DateTime Skapad);

    [HttpGet("{id:int}/diagnosforslag")]
    [Authorize(Roles = "Terapeut,Admin")]
    public async Task<ActionResult<IEnumerable<DiagnosForslagSvar>>> HamtaDiagnosforslag(int id)
    {
        var forslag = await _db.DiagnosForslag
            .AsNoTracking()
            .Where(d => d.KonsultationId == id)
            .OrderByDescending(d => d.Sannolikhet)
            .Select(d => new DiagnosForslagSvar(
                d.Id,
                d.KonsultationId,
                d.Diagnos,
                d.Sannolikhet,
                d.Motivering,
                d.Rekommendation,
                d.Skapad))
            .ToListAsync();

        return Ok(forslag);
    }

    [HttpPost("{id:int}/diagnosforslag")]
    [Authorize(Roles = "Terapeut,Admin")]
    public async Task<ActionResult<IEnumerable<DiagnosForslagSvar>>> SkapaDiagnosforslag(int id)
    {
        var konsultation = await _db.Konsultationer.FindAsync(id);
        if (konsultation is null)
            return NotFound();

        var resultat = await _aiDiagnosService.GenereraForslagAsync(
            konsultation.Typ,
            konsultation.Symptom,
            konsultation.Bakgrund);

        var entiteter = resultat.Select(r => new DiagnosForslag
        {
            KonsultationId = id,
            Diagnos = r.Diagnos,
            Sannolikhet = r.Sannolikhet,
            Motivering = r.Motivering,
            Rekommendation = null,
            Skapad = DateTime.UtcNow
        }).ToList();

        _db.DiagnosForslag.AddRange(entiteter);
        await _db.SaveChangesAsync();

        var svar = entiteter.Select(e => new DiagnosForslagSvar(
            e.Id,
            e.KonsultationId,
            e.Diagnos,
            e.Sannolikhet,
            e.Motivering,
            e.Rekommendation,
            e.Skapad));

        return Ok(svar);
    }
}
