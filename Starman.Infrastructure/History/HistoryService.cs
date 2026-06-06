using Starman.Application.History;
using Starman.Domain;
using Starman.Infrastructure.Persistence;
using System.Globalization;
using Microsoft.EntityFrameworkCore;

namespace Starman.Infrastructure.History;

public class HistoryService(AppDbContext db) : IHistoryService
{
    public async Task<HistoryItem> MarkSeenAsync(int userId, MarkSeenRequest request)
    {
        DateTime.TryParse($"{request.Date} {request.Time}", CultureInfo.InvariantCulture, DateTimeStyles.None, out var observationDate);

        var sighting = new Sighting
        {
            UserId = userId,
            BodyName = request.BodyName,
            ObservationDate = observationDate,
            Altitude = request.Altitude,
            Azimuth = request.Azimuth,
            CardinalDirection = request.CardinalDirection,
            Magnitude = request.Magnitude,
            Message = request.Message,
            SeenAt = DateTime.Now
        };

        db.Sightings.Add(sighting);
        await db.SaveChangesAsync();

        return ToHistoryItem(sighting);
    }

    public async Task<List<HistoryItem>> GetHistoryAsync(int userId)
    {
        var sightings = await db.Sightings
            .Where(s => s.UserId == userId)
            .OrderByDescending(s => s.SeenAt)
            .ToListAsync();

        return sightings.Select(ToHistoryItem).ToList();
    }

    private static HistoryItem ToHistoryItem(Sighting sighting) => new()
    {
        Id = sighting.Id,
        BodyName = sighting.BodyName,
        ObservationDate = sighting.ObservationDate.ToString("yyyy-MM-dd HH:mm"),
        Altitude = sighting.Altitude,
        Azimuth = sighting.Azimuth,
        CardinalDirection = sighting.CardinalDirection,
        Magnitude = sighting.Magnitude,
        Message = sighting.Message,
        SeenAt = sighting.SeenAt.ToString("yyyy-MM-dd HH:mm")
    };
}
