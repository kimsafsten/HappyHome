using HappyHome.Core.Enums;
using HappyHome.Core.Models;
using HappyHome.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace HappyHome.Api.Services;

public interface ITerapeutService
{
    Task<IEnumerable<Terapeut>> HämtaAktiva();
    Task<Terapeut?> HämtaEn(int id);
    Task<IEnumerable<Terapeut>> HämtaBySpecialisering(TerapiTyp typ);
    Task<Terapeut> Skapa(Terapeut terapeut);
    Task<ServiceResultat<bool>> Uppdatera(int id, Terapeut input);
    Task<ServiceResultat<bool>> Inaktivera(int id);
}

public class TerapeutService(HappyHomeDbContext db) : ITerapeutService
{
    public async Task<IEnumerable<Terapeut>> HämtaAktiva()
        => await db.Terapeuter.AsNoTracking().Where(t => t.Aktiv).ToListAsync();

    public async Task<Terapeut?> HämtaEn(int id)
        => await db.Terapeuter.FindAsync(id);

    public async Task<IEnumerable<Terapeut>> HämtaBySpecialisering(TerapiTyp typ)
        => await db.Terapeuter
            .AsNoTracking()
            .Where(t => t.Aktiv && t.Specialiseringar.Contains(typ))
            .ToListAsync();

    public async Task<Terapeut> Skapa(Terapeut terapeut)
    {
        terapeut.Id = 0;
        terapeut.Skapad = DateTime.UtcNow;
        if (terapeut.AktivFromDatum == default) terapeut.AktivFromDatum = DateTime.UtcNow;
        db.Terapeuter.Add(terapeut);
        await db.SaveChangesAsync();
        return terapeut;
    }

    public async Task<ServiceResultat<bool>> Uppdatera(int id, Terapeut input)
    {
        var t = await db.Terapeuter.FindAsync(id);
        if (t is null) return ServiceResultat<bool>.EjHittad("Terapeuten finns inte.");

        t.Förnamn = input.Förnamn;
        t.Efternamn = input.Efternamn;
        t.Epost = input.Epost;
        t.Roll = input.Roll;
        t.Specialiseringar = input.Specialiseringar ?? new();
        t.AktivFromDatum = input.AktivFromDatum;
        t.Aktiv = input.Aktiv;

        await db.SaveChangesAsync();
        return ServiceResultat<bool>.Ok(true);
    }

    public async Task<ServiceResultat<bool>> Inaktivera(int id)
    {
        var t = await db.Terapeuter.FindAsync(id);
        if (t is null) return ServiceResultat<bool>.EjHittad("Terapeuten finns inte.");

        t.Aktiv = false;
        await db.SaveChangesAsync();
        return ServiceResultat<bool>.Ok(true);
    }
}
