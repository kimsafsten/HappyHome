using HappyHome.Api.Auth;
using HappyHome.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace HappyHome.Api.Services;

public record LoginResultat(string Token, DateTime UtgårUtc, AnvändarInfo Användare);
public record AnvändarInfo(int Id, string Epost, string Roll, int? KlientId, int? TerapeutId);

public interface IAuthService
{
    Task<ServiceResultat<LoginResultat>> Login(string epost, string lösenord);
}

public class AuthService(HappyHomeDbContext db, JwtTokenService jwt) : IAuthService
{
    public async Task<ServiceResultat<LoginResultat>> Login(string epost, string lösenord)
    {
        var användare = await db.Användare.FirstOrDefaultAsync(a => a.Epost == epost);

        // Generic felmeddelande: avslöja aldrig OM kontot finns.
        if (användare is null || !BCrypt.Net.BCrypt.Verify(lösenord, användare.LösenordHash))
            return ServiceResultat<LoginResultat>.Otillåten("Fel epost eller lösenord.");

        var (token, utgår) = jwt.Skapa(användare);
        var info = new AnvändarInfo(
            användare.Id, användare.Epost, användare.Roll.ToString(),
            användare.KlientId, användare.TerapeutId);

        return ServiceResultat<LoginResultat>.Ok(new LoginResultat(token, utgår, info));
    }
}
