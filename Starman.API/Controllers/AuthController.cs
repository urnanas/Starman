using Microsoft.AspNetCore.Mvc;
using Starman.Application.Auth;

namespace Starman.API.Controllers;

[ApiController]
public class AuthController(IAuthService auth) : ControllerBase
{
    [HttpPost("/login")]
    public async Task<ActionResult<LoginResponse>> Login(LoginRequest req)
    {
        var res = await auth.LoginAsync(req);
        if (res is null)
            return Unauthorized(new { message = "Usuário ou senha inválidos" });

        return Ok(res);
    }
}
