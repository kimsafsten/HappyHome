using HappyHome.Core.Enums;
using HappyHome.Core.Models;
using HappyHome.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace HappyHome.Api.Services;

public interface ITidsluckaService
{
    Task<IEnumerable<string>> LedigaDagar(int terapeutId);
    Task<IEnumerable<Tidslucka>> Tillgängliga(int terapeutId, DateTime datum);
    Task<ServiceResultat<Tidslucka>> Skapa(Tidslucka lucka);
    Task<ServiceResultat<bool>> TaBort(int id);
}

public class TidsluckaService(HappyHomeDbContext db) : ITidsluckaService
{
    public async Task<IEnumerable<string>> LedigaDagar(int terapeutId)
    {
        var nu = DateTime.UtcNow.Date;
        var dagar = await db.Tidsluckor.AsNoTracking()
            .Where(tl => tl.TerapeutId == terapeutId
                         && tl.Status == TidsluckaStatus.Ledig
                         && tl.Start >= nu)
            .Select(tl => tl.Start.Date)
            .Distinct()
            .OrderBy(d => d)
            .ToListAsync();
        return dagar.Select(d => d.ToString("yyyy-MM-dd"));
    }

    public async Task<IEnumerable<Tidslucka>> Tillgängliga(int terapeutId, DateTime datum)
    {
        var dagensSlut = datum.Date.AddDays(1);
        return await db.Tidsluckor.AsNoTracking()
            .Where(tl => tl.TerapeutId == terapeutId
                         && tl.Status == TidsluckaStatus.Ledig
                         && tl.Start >= datum.Date
                         && tl.Start < dagensSlut)
            .OrderBy(tl => tl.Start)
            .ToListAsync();
    }

    public async Task<ServiceResultat<Tidslucka>> Skapa(Tidslucka lucka)
    {
        var terapeut = await db.Terapeuter.FindAsync(lucka.TerapeutId);
        if (terapeut is null)
            return ServiceResultat<Tidslucka>.UgiltInput("Terapeuten finns inte.");
        if (!terapeut.Aktiv)
            return ServiceResultat<Tidslucka>.UgiltInput("Terapeuten är inaktiverad.");
        if (lucka.Slut <= lucka.Start)
            return ServiceResultat<Tidslucka>.UgiltInput("Slut måste vara efter Start.");

        lucka.Id = 0;
        lucka.Status = TidsluckaStatus.Ledig;
        lucka.Skapad = DateTime.UtcNow;

        db.Tidsluckor.Add(lucka);
        await db.SaveChangesAsync();
        return ServiceResultat<Tidslucka>.Ok(lucka);
    }

    public async Task<ServiceResultat<bool>> TaBort(int id)
    {
        var lucka = await db.Tidsluckor.Include(tl => tl.Bokning).FirstOrDefaultAsync(tl => tl.Id == id);
        if (lucka is null)
            return ServiceResultat<bool>.EjHittad("Tidsluckan finns inte.");
        if (lucka.Bokning is not null)
            return ServiceResultat<bool>.Konflikt("Tidsluckan har en aktiv bokning och kan inte tas bort.");

        db.Tidsluckor.Remove(lucka);
        await db.SaveChangesAsync();
        return ServiceResultat<bool>.Ok(true);
    }
}
