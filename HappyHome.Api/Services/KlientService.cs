using HappyHome.Core.Models;
using HappyHome.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace HappyHome.Api.Services;

public interface IKlientService
{
    Task<IEnumerable<Klient>> HämtaAlla();
    Task<Klient?> HämtaEn(int id);
    Task<Klient> Skapa(Klient klient);
}

public class KlientService(HappyHomeDbContext db) : IKlientService
{
    public async Task<IEnumerable<Klient>> HämtaAlla()
        => await db.Klienter.AsNoTracking().ToListAsync();

    public async Task<Klient?> HämtaEn(int id)
        => await db.Klienter.FindAsync(id);

    public async Task<Klient> Skapa(Klient klient)
    {
        klient.Id = 0;
        klient.Skapad = DateTime.UtcNow;
        db.Klienter.Add(klient);
        await db.SaveChangesAsync();
        return klient;
    }
}
