using Starman.Application.Sky;
using System.Globalization;
using System.Text.Json;
using Microsoft.Extensions.Caching.Memory;

namespace Starman.Infrastructure.Sky;

public class SkyForecastService(AstronomyClient astronomy, IMemoryCache cache) : ISkyForecastService
{
    private static readonly int[] NightHours = [18, 19, 20, 21, 22, 23, 0, 1, 2, 3, 4, 5, 6];
    private const int ForecastDays = 15;

    public async Task<SkyForecastResponse> GetForecastAsync(double latitude, double longitude, double elevation)
    {
        var now = DateTime.Now;
        var cacheKey = $"forecast_{latitude:F4}_{longitude:F4}_{now:yyyyMMdd}";
        if (cache.TryGetValue(cacheKey, out SkyForecastResponse? cached) && cached != null)
            return cached;

        var today = now.Date;
        var until = today.AddDays(ForecastDays);

        var tasks = NightHours.Select(hour =>
            astronomy.GetPositionsRangeAsync(latitude, longitude, elevation, today, until, hour));
        var snapshots = await Task.WhenAll(tasks);

        var candidates = CollectVisible(snapshots, now);

        var bodies = candidates
            .GroupBy(c => c.BodyName)
            .Select(group => ToForecast(group.OrderBy(c => c.When).First(), now))
            .OrderBy(b => b.Date).ThenBy(b => b.Time)
            .ToList();

        var response = new SkyForecastResponse { Bodies = bodies };
        cache.Set(cacheKey, response, TimeSpan.FromHours(4));
        return response;
    }

    private static List<Candidate> CollectVisible(IEnumerable<List<JsonElement>> snapshots, DateTime now)
    {
        var candidates = new List<Candidate>();

        foreach (var rows in snapshots)
        {
            var sunAltitudes = BuildSunAltitudeLookup(rows);

            foreach (var row in rows)
            {
                var name = AstronomyParser.BodyName(row);
                if (name is "Sun" or "Earth" or "Moon") continue;

                foreach (var position in row.GetProperty("positions").EnumerateArray())
                {
                    var date = position.GetProperty("date").GetString() ?? "";
                    if (!DateTime.TryParse(date, CultureInfo.InvariantCulture, DateTimeStyles.None, out var when))
                        continue;
                    if (when <= now) continue;

                    if (!AstronomyParser.TryReadHorizontal(position, out var altitude, out var azimuth)) continue;
                    var magnitude = AstronomyParser.ReadMagnitude(position);

                    if (!sunAltitudes.TryGetValue(date, out var sunAltitude)) continue;
                    if (!AstronomyParser.IsVisible(altitude, sunAltitude, magnitude)) continue;

                    candidates.Add(new Candidate(name, when, altitude, azimuth, magnitude));
                }
            }
        }

        return candidates;
    }

    private static BodyForecast ToForecast(Candidate candidate, DateTime now)
    {
        var localizedName = SkyMapper.TranslateBody(candidate.BodyName);
        return new BodyForecast
        {
            BodyName = localizedName,
            Date = candidate.When.ToString("yyyy-MM-dd"),
            Time = candidate.When.ToString("HH:mm"),
            Altitude = Math.Round(candidate.Altitude, 2),
            Azimuth = Math.Round(candidate.Azimuth, 2),
            CardinalDirection = SkyMapper.ToCardinal(candidate.Azimuth),
            Magnitude = Math.Round(candidate.Magnitude, 2),
            Message = BuildMessage(localizedName, candidate.When, SkyMapper.ToCardinalFull(candidate.Azimuth), now)
        };
    }

    private static string BuildMessage(string bodyName, DateTime when, string direction, DateTime now)
    {
        var days = (when.Date - now.Date).Days;
        var whenText = days switch
        {
            0 => "hoje",
            1 => "amanhã",
            _ => $"em {days} dias ({when:dd/MM})"
        };
        return $"Você poderá ver {bodyName} {whenText}, às {when:HH:mm}, olhando para o {direction}.";
    }

    private static Dictionary<string, double> BuildSunAltitudeLookup(List<JsonElement> rows)
    {
        var lookup = new Dictionary<string, double>();
        foreach (var row in rows)
        {
            if (AstronomyParser.BodyName(row) != "Sun") continue;
            foreach (var position in row.GetProperty("positions").EnumerateArray())
            {
                var date = position.GetProperty("date").GetString() ?? "";
                if (AstronomyParser.TryReadHorizontal(position, out var altitude, out _))
                    lookup[date] = altitude;
            }
            break;
        }
        return lookup;
    }

    private readonly record struct Candidate(string BodyName, DateTime When, double Altitude, double Azimuth, double Magnitude);
}
