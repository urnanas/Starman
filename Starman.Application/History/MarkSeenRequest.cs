namespace Starman.Application.History;

public class MarkSeenRequest
{
    public string BodyName { get; set; } = string.Empty;
    public string Date { get; set; } = string.Empty;
    public string Time { get; set; } = string.Empty;
    public double Altitude { get; set; }
    public double Azimuth { get; set; }
    public string CardinalDirection { get; set; } = string.Empty;
    public double Magnitude { get; set; }
    public string Message { get; set; } = string.Empty;
}
