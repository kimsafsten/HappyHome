using HappyHome.Core.Enums;
using HappyHome.Core.Models;
using HappyHome.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace HappyHome.Api.Services;

public record NyBokningInput(int KlientId, int TidsluckaId, TerapiTyp TerapiTyp, string AnledningTillBesok);

public interface IBokningService
{
    Task<IEnumerable<Bokning>> HämtaFörKlient(int klientId);
    Task<IEnumerable<Bokning>> HämtaFörTerapeut(int terapeutId);
    Task<Bokning?> HämtaEn(int id);
    Task<ServiceResultat<Bokning>> Skapa(NyBokningInput input);
    Task<ServiceResultat<bool>> ÄndraStatus(int id, BokningStatus status);
}

public class BokningService(HappyHomeDbContext db) : IBokningService
{
    public async Task<IEnumerable<Bokning>> HämtaFörKlient(int klientId)
        => await db.Bokningar.AsNoTracking()
            .Include(b => b.Tidslucka).ThenInclude(t => t!.Terapeut)
            .Where(b => b.KlientId == klientId)
            .OrderByDescending(b => b.Tidslucka!.Start)
            .ToListAsync();

    public async Task<IEnumerable<Bokning>> HämtaFörTerapeut(int terapeutId)
        => await db.Bokningar.AsNoTracking()
            .Include(b => b.Tidslucka)
            .Include(b => b.Klient)
            .Where(b => b.Tidslucka!.TerapeutId == terapeutId)
            .OrderBy(b => b.Tidslucka!.Start)
            .ToListAsync();

    public async Task<Bokning?> HämtaEn(int id)
        => await db.Bokningar
            .Include(b => b.Tidslucka).ThenInclude(t => t!.Terapeut)
            .FirstOrDefaultAsync(b => b.Id == id);

    public async Task<ServiceResultat<Bokning>> Skapa(NyBokningInput input)
    {
        var klient = await db.Klienter.FindAsync(input.KlientId);
        if (klient is null)
            return ServiceResultat<Bokning>.UgiltInput("Klienten finns inte.");

        var lucka = await db.Tidsluckor
            .Include(tl => tl.Terapeut)
            .Include(tl => tl.Bokning)
            .FirstOrDefaultAsync(tl => tl.Id == input.TidsluckaId);
        if (lucka is null)
            return ServiceResultat<Bokning>.UgiltInput("Tidsluckan finns inte.");

        if (lucka.Status != TidsluckaStatus.Ledig || lucka.Bokning is not null)
            return ServiceResultat<Bokning>.Konflikt("Tidsluckan är redan bokad.");

        if (lucka.Terapeut is null || !lucka.Terapeut.Aktiv)
            return ServiceResultat<Bokning>.UgiltInput("Terapeuten är inte aktiv.");

        if (!lucka.Terapeut.Specialiseringar.Contains(input.TerapiTyp))
            return ServiceResultat<Bokning>.UgiltInput($"Terapeuten erbjuder inte terapityp '{input.TerapiTyp}'.");

        var dagensStart = lucka.Start.Date;
        var dagensSlut = dagensStart.AddDays(1);
        var harAktivSammaDag = await db.Bokningar
            .Include(b => b.Tidslucka)
            .AnyAsync(b => b.KlientId == input.KlientId
                           && b.Status == BokningStatus.Bokad
                           && b.Tidslucka!.Start >= dagensStart
                           && b.Tidslucka!.Start < dagensSlut);
        if (harAktivSammaDag)
            return ServiceResultat<Bokning>.Konflikt("Klienten har redan en aktiv bokning samma dag.");

        var bokning = new Bokning
        {
            KlientId = input.KlientId,
            TidsluckaId = input.TidsluckaId,
            TerapiTyp = input.TerapiTyp,
            AnledningTillBesok = input.AnledningTillBesok ?? string.Empty,
            Status = BokningStatus.Bokad,
            Skapad = DateTime.UtcNow
        };

        lucka.Status = TidsluckaStatus.Bokad;
        db.Bokningar.Add(bokning);
        await db.SaveChangesAsync();
        return ServiceResultat<Bokning>.Ok(bokning);
    }

    public async Task<ServiceResultat<bool>> ÄndraStatus(int id, BokningStatus status)
    {
        var bokning = await db.Bokningar.Include(b => b.Tidslucka).FirstOrDefaultAsync(b => b.Id == id);
        if (bokning is null)
            return ServiceResultat<bool>.EjHittad("Bokningen finns inte.");

        bokning.Status = status;

        if (status == BokningStatus.Avbokad && bokning.Tidslucka is not null)
            bokning.Tidslucka.Status = TidsluckaStatus.Ledig;

        await db.SaveChangesAsync();
        return ServiceResultat<bool>.Ok(true);
    }
}
