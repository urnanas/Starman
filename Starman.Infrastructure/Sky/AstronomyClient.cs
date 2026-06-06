using System.Text;
using System.Text.Json;

namespace Starman.Infrastructure.Sky;

public class AstronomyClient
{
    private readonly HttpClient _http;
    private readonly string _authHeader;
    private const string BaseUrl = "https://api.astronomyapi.com/api/v2";

    public AstronomyClient(HttpClient http, string appId, string appSecret)
    {
        _http = http;
        var credentials = Convert.ToBase64String(Encoding.UTF8.GetBytes($"{appId}:{appSecret}"));
        _authHeader = $"Basic {credentials}";
    }

    public async Task<List<JsonElement>> GetPositionsRangeAsync(double lat, double lon, double elevation, DateTime fromDate, DateTime toDate, int hour)
    {
        var timeStr = $"{hour:D2}:00:00";
        var url = $"{BaseUrl}/bodies/positions?" +
            $"latitude={lat}&longitude={lon}&elevation={elevation}&" +
            $"from_date={fromDate:yyyy-MM-dd}&to_date={toDate:yyyy-MM-dd}&time={timeStr}&output=rows";

        return await GetBodiesAsync(url);
    }

    public async Task<List<JsonElement>> GetPositionsAsync(double lat, double lon, double elevation, DateTime date, TimeSpan time)
    {
        var timeStr = $"{time.Hours:D2}:{time.Minutes:D2}:{time.Seconds:D2}";
        var dateStr = date.ToString("yyyy-MM-dd");

        var url = $"{BaseUrl}/bodies/positions?" +
            $"latitude={lat}&longitude={lon}&elevation={elevation}&" +
            $"from_date={dateStr}&to_date={dateStr}&time={timeStr}&output=rows";

        return await GetBodiesAsync(url);
    }

    private async Task<List<JsonElement>> GetBodiesAsync(string url)
    {
        var req = new HttpRequestMessage(HttpMethod.Get, url);
        req.Headers.Add("Authorization", _authHeader);

        var resp = await _http.SendAsync(req);
        if (!resp.IsSuccessStatusCode)
            return [];

        var json = await resp.Content.ReadAsStringAsync();
        var doc = JsonDocument.Parse(json);
        var rows = doc.RootElement.GetProperty("data").GetProperty("rows");

        var bodies = new List<JsonElement>();
        foreach (var row in rows.EnumerateArray())
            bodies.Add(row.Clone());

        return bodies;
    }
}
