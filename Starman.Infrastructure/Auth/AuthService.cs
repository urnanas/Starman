using Starman.Application.Auth;
using Starman.Infrastructure.Persistence;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Microsoft.IdentityModel.Tokens;
using System.Text;

namespace Starman.Infrastructure.Auth;

public class AuthService(AppDbContext db, string jwtSecret) : IAuthService
{
    public Task<LoginResponse?> LoginAsync(LoginRequest request)
    {
        var user = db.Users.FirstOrDefault(u => u.Name == request.Name);
        if (user is null || !BCrypt.Net.BCrypt.Verify(request.Password, user.PasswordHash))
            return Task.FromResult<LoginResponse?>(null);

        var token = GenerateToken(user);
        return Task.FromResult<LoginResponse?>(new LoginResponse { Token = token, Name = user.Name });
    }

    private string GenerateToken(Domain.User user)
    {
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtSecret));
        var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

        var claims = new[]
        {
            new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new Claim(ClaimTypes.Name, user.Name)
        };

        var token = new JwtSecurityToken(
            issuer: "Starman",
            audience: "StarmanClient",
            claims: claims,
            expires: DateTime.UtcNow.AddHours(24),
            signingCredentials: creds);

        return new JwtSecurityTokenHandler().WriteToken(token);
    }
}
