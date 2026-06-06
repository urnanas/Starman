using System.Globalization;
using System.Text.Json;

namespace Starman.Infrastructure.Sky;

internal static class AstronomyParser
{
    public const double MissingMagnitude = 99;

    private const double MinAltitude = 5;
    private const double MaxSunAltitude = -6;
    private const double MaxMagnitude = 4;

    public static string BodyName(JsonElement row) =>
        row.GetProperty("body").GetProperty("name").GetString() ?? "";

    public static bool TryReadHorizontal(JsonElement position, out double altitude, out double azimuth)
    {
        altitude = 0;
        azimuth = 0;
        var horizontal = position.GetProperty("position").GetProperty("horizontal");
        return TryReadDegrees(horizontal.GetProperty("altitude"), out altitude)
            && TryReadDegrees(horizontal.GetProperty("azimuth"), out azimuth);
    }

    public static double ReadMagnitude(JsonElement position)
    {
        if (position.TryGetProperty("extraInfo", out var extraInfo) &&
            extraInfo.TryGetProperty("magnitude", out var magnitude) &&
            magnitude.ValueKind != JsonValueKind.Null)
            return magnitude.ValueKind == JsonValueKind.Number
                ? magnitude.GetDouble()
                : double.TryParse(magnitude.GetString(), NumberStyles.Any, CultureInfo.InvariantCulture, out var m) ? m : MissingMagnitude;

        return MissingMagnitude;
    }

    public static bool IsVisible(double altitude, double sunAltitude, double magnitude) =>
        altitude > MinAltitude && sunAltitude < MaxSunAltitude && magnitude <= MaxMagnitude;

    private static bool TryReadDegrees(JsonElement angle, out double degrees) =>
        double.TryParse(angle.GetProperty("degrees").GetString(), NumberStyles.Any, CultureInfo.InvariantCulture, out degrees);
}
