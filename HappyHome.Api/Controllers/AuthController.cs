using System.Security.Claims;
using HappyHome.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HappyHome.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AuthController(IAuthService authService) : ControllerBase
{
    public record LoginInput(string Epost, string Lösenord);

    [AllowAnonymous]
    [HttpPost("login")]
    public async Task<ActionResult<LoginResultat>> Login(LoginInput input)
    {
        var result = await authService.Login(input.Epost, input.Lösenord);
        return result.FelTyp == ServiceFelTyp.Otillåten
            ? Unauthorized(new { message = result.Fel })
            : Ok(result.Value);
    }

    [Authorize]
    [HttpGet("me")]
    public ActionResult<AnvändarInfo> Me()
    {
        var id = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        var epost = User.FindFirstValue(ClaimTypes.Email) ?? "";
        var roll = User.FindFirstValue(ClaimTypes.Role) ?? "";
        var klientId = int.TryParse(User.FindFirstValue("klientId"), out var k) ? k : (int?)null;
        var terapeutId = int.TryParse(User.FindFirstValue("terapeutId"), out var t) ? t : (int?)null;
        return Ok(new AnvändarInfo(id, epost, roll, klientId, terapeutId));
    }
}
