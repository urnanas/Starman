namespace Starman.Application.Sky;

public class SkyResponse
{
    public List<SkySighting> VisibleBodies { get; set; } = new();
    public string MainMessage { get; set; } = string.Empty;
}
