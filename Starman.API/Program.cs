using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.IdentityModel.Tokens;
using System.Text;
using Starman.Application.Auth;
using Starman.Application.Sky;
using Starman.Application.History;
using Starman.Infrastructure.Auth;
using Starman.Infrastructure.Sky;
using Starman.Infrastructure.History;
using Starman.Infrastructure.Persistence;

var builder = WebApplication.CreateBuilder(args);

var jwtSecret = builder.Configuration["Jwt:Secret"] ?? "";
var appId = builder.Configuration["Astronomy:ApplicationId"] ?? "";
var appSecret = builder.Configuration["Astronomy:ApplicationSecret"] ?? "";
var connStr = builder.Configuration.GetConnectionString("DefaultConnection") ?? "";

builder.Services.AddDbContext<AppDbContext>(opt => opt.UseNpgsql(connStr));

builder.Services.AddScoped<IAuthService>(sp =>
    new AuthService(sp.GetRequiredService<AppDbContext>(), jwtSecret));

builder.Services.AddScoped<ISkyService>(sp =>
    new SkyService(
        new AstronomyClient(sp.GetRequiredService<IHttpClientFactory>().CreateClient(), appId, appSecret),
        sp.GetRequiredService<IMemoryCache>()));

builder.Services.AddScoped<ISkyForecastService>(sp =>
    new SkyForecastService(
        new AstronomyClient(sp.GetRequiredService<IHttpClientFactory>().CreateClient(), appId, appSecret),
        sp.GetRequiredService<IMemoryCache>()));

builder.Services.AddScoped<IHistoryService>(sp =>
    new HistoryService(sp.GetRequiredService<AppDbContext>()));

builder.Services.AddMemoryCache();
builder.Services.AddHttpClient();

builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(opt =>
    {
        opt.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtSecret)),
            ValidateIssuer = true,
            ValidIssuer = "Starman",
            ValidateAudience = true,
            ValidAudience = "StarmanClient",
            ValidateLifetime = true
        };
    });

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    try
    {
        using var scope = app.Services.CreateScope();
        scope.ServiceProvider.GetRequiredService<AppDbContext>().Database.Migrate();
    }
    catch (Exception ex)
    {
        app.Logger.LogWarning("Migration falhou: {Message}", ex.Message);
    }

    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();

app.Run();
