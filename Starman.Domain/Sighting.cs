namespace Starman.Domain;

public class Sighting
{
    public int Id { get; set; }
    public int UserId { get; set; }
    public string BodyName { get; set; } = string.Empty;
    public DateTime ObservationDate { get; set; }
    public double Altitude { get; set; }
    public double Azimuth { get; set; }
    public string CardinalDirection { get; set; } = string.Empty;
    public double Magnitude { get; set; }
    public string Message { get; set; } = string.Empty;
    public DateTime SeenAt { get; set; }
}
