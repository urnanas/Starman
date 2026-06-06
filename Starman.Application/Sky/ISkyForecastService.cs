namespace Starman.Application.Sky;

public interface ISkyForecastService
{
    Task<SkyForecastResponse> GetForecastAsync(double latitude, double longitude, double elevation);
}
