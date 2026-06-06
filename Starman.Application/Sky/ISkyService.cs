namespace Starman.Application.Sky;

public interface ISkyService
{
    Task<SkyResponse> GetSkyAsync(double latitude, double longitude, double elevation, string name);
}
