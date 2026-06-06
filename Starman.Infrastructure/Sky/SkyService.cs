using Starman.Application.Sky;
using System.Text.Json;
using Microsoft.Extensions.Caching.Memory;

namespace Starman.Infrastructure.Sky;

public class SkyService(AstronomyClient astronomy, IMemoryCache cache) : ISkyService
{
    public async Task<SkyResponse> GetSkyAsync(double latitude, double longitude, double elevation, string name)
    {
        var now = DateTime.Now;
        var cacheKey = $"sky_{latitude:F4}_{longitude:F4}_{now:yyyyMMddHH}";

        if (cache.TryGetValue(cacheKey, out List<SkySighting>? cached) && cached != null)
            return BuildResponse(cached, name);

        var rows = await astronomy.GetPositionsAsync(latitude, longitude, elevation, now.Date, now.TimeOfDay);
        var visible = FilterVisible(rows, now).OrderBy(b => b.Magnitude).ToList();

        cache.Set(cacheKey, visible, TimeSpan.FromMinutes(30));

        return BuildResponse(visible, name);
    }

    private static List<SkySighting> FilterVisible(List<JsonElement> rows, DateTime now)
    {
        var result = new List<SkySighting>();
        var sunAltitude = GetSunAltitude(rows);

        foreach (var row in rows)
        {
            var name = AstronomyParser.BodyName(row);
            if (name is "Earth" or "Sun" or "Moon") continue;

            var positions = row.GetProperty("positions");
            if (positions.GetArrayLength() == 0) continue;

            var position = positions[0];
            if (!AstronomyParser.TryReadHorizontal(position, out var altitude, out var azimuth)) continue;
            var magnitude = AstronomyParser.ReadMagnitude(position);

            if (!AstronomyParser.IsVisible(altitude, sunAltitude, magnitude)) continue;

            var minutesVisible = (int)Math.Min(altitude / 0.25, 240);

            result.Add(new SkySighting
            {
                BodyName = SkyMapper.TranslateBody(name),
                Altitude = Math.Round(altitude, 2),
                Azimuth = Math.Round(azimuth, 2),
                Magnitude = Math.Round(magnitude, 2),
                CardinalDirection = SkyMapper.ToCardinal(azimuth),
                VisibilityStart = now.ToString("HH:mm"),
                VisibilityEnd = now.AddMinutes(minutesVisible).ToString("HH:mm")
            });
        }

        return result;
    }

    private static double GetSunAltitude(List<JsonElement> rows)
    {
        foreach (var row in rows)
        {
            if (AstronomyParser.BodyName(row) != "Sun") continue;

            var positions = row.GetProperty("positions");
            if (positions.GetArrayLength() == 0) return -90;

            return AstronomyParser.TryReadHorizontal(positions[0], out var altitude, out _) ? altitude : -90;
        }
        return -90;
    }

    private static SkyResponse BuildResponse(List<SkySighting> visible, string name)
    {
        var hour = DateTime.Now.Hour;
        var greeting = hour < 12 ? "Bom dia" : hour < 18 ? "Boa tarde" : "Boa noite";

        if (visible.Count == 0)
            return new SkyResponse
            {
                VisibleBodies = visible,
                MainMessage = $"{greeting}, {name}. Nenhum astro brilhante está visível agora."
            };

        var best = visible.First();
        var direction = SkyMapper.ToCardinalFull(best.Azimuth);

        var message = $"{greeting}, {name}. " +
                      $"Se você olhar para o céu entre {best.VisibilityStart} e {best.VisibilityEnd}, " +
                      $"ao seu {direction}, " +
                      $"poderá ver {best.BodyName}.";

        return new SkyResponse
        {
            VisibleBodies = visible,
            MainMessage = message
        };
    }
}
