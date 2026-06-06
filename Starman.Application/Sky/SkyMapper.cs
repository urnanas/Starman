namespace Starman.Application.Sky;

public static class SkyMapper
{
    private static readonly string[] CompassShort =
    [
        "N", "NNE", "NE", "ENE", "L", "ESE", "SE", "SSE",
        "S", "SSO", "SO", "OSO", "O", "ONO", "NO", "NNO"
    ];

    private static readonly string[] CompassFull =
    [
        "norte", "norte-nordeste", "nordeste", "leste-nordeste",
        "leste", "leste-sudeste", "sudeste", "sul-sudeste",
        "sul", "sul-sudoeste", "sudoeste", "oeste-sudoeste",
        "oeste", "oeste-noroeste", "noroeste", "norte-noroeste"
    ];

    private static readonly Dictionary<string, string> BodyNamesPtBr = new()
    {
        ["Moon"] = "Lua", ["Mercury"] = "Mercúrio", ["Venus"] = "Vênus",
        ["Mars"] = "Marte", ["Jupiter"] = "Júpiter", ["Saturn"] = "Saturno",
        ["Uranus"] = "Urano", ["Neptune"] = "Netuno", ["Pluto"] = "Plutão"
    };

    public static int CompassIndex(double azimuth) => (int)Math.Round(azimuth / 22.5) % 16;

    public static string ToCardinal(double azimuth) => CompassShort[CompassIndex(azimuth)];

    public static string ToCardinalFull(double azimuth) => CompassFull[CompassIndex(azimuth)];

    public static string TranslateBody(string englishName) =>
        BodyNamesPtBr.TryGetValue(englishName, out var name) ? name : englishName;
}
