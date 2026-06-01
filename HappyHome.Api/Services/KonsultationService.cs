using HappyHome.Core.Interfaces;
using HappyHome.Core.Models;
using HappyHome.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace HappyHome.Api.Services;

public record DiagnosForslagSvar(
    int Id,
    int KonsultationId,
    string Diagnos,
    int Sannolikhet,
    string Motivering,
    string? Rekommendation,
    DateTime Skapad);

public interface IKonsultationService
{
    Task<IEnumerable<DiagnosForslagSvar>> HämtaDiagnosförslag(int konsultationId);
    Task<ServiceResultat<IEnumerable<DiagnosForslagSvar>>> SkapaDiagnosförslag(int konsultationId);
}

public class KonsultationService(HappyHomeDbContext db, IAiDiagnosService aiDiagnosService) : IKonsultationService
{
    public async Task<IEnumerable<DiagnosForslagSvar>> HämtaDiagnosförslag(int konsultationId)
        => await db.DiagnosForslag
            .AsNoTracking()
            .Where(d => d.KonsultationId == konsultationId)
            .OrderByDescending(d => d.Sannolikhet)
            .Select(d => new DiagnosForslagSvar(
                d.Id, d.KonsultationId, d.Diagnos, d.Sannolikhet, d.Motivering, d.Rekommendation, d.Skapad))
            .ToListAsync();

    public async Task<ServiceResultat<IEnumerable<DiagnosForslagSvar>>> SkapaDiagnosförslag(int konsultationId)
    {
        var konsultation = await db.Konsultationer.FindAsync(konsultationId);
        if (konsultation is null)
            return ServiceResultat<IEnumerable<DiagnosForslagSvar>>.EjHittad("Konsultationen finns inte.");

        var resultat = await aiDiagnosService.GenereraForslagAsync(
            konsultation.Typ, konsultation.Symptom, konsultation.Bakgrund);

        var entiteter = resultat.Select(r => new DiagnosForslag
        {
            KonsultationId = konsultationId,
            Diagnos = r.Diagnos,
            Sannolikhet = r.Sannolikhet,
            Motivering = r.Motivering,
            Rekommendation = null,
            Skapad = DateTime.UtcNow
        }).ToList();

        db.DiagnosForslag.AddRange(entiteter);
        await db.SaveChangesAsync();

        IEnumerable<DiagnosForslagSvar> svar = entiteter.Select(e => new DiagnosForslagSvar(
            e.Id, e.KonsultationId, e.Diagnos, e.Sannolikhet, e.Motivering, e.Rekommendation, e.Skapad));

        return ServiceResultat<IEnumerable<DiagnosForslagSvar>>.Ok(svar);
    }
}
