namespace Starman.Application.History;

public class HistoryItem
{
    public int Id { get; set; }
    public string BodyName { get; set; } = string.Empty;
    public string ObservationDate { get; set; } = string.Empty;
    public double Altitude { get; set; }
    public double Azimuth { get; set; }
    public string CardinalDirection { get; set; } = string.Empty;
    public double Magnitude { get; set; }
    public string Message { get; set; } = string.Empty;
    public string SeenAt { get; set; } = string.Empty;
}
