namespace Starman.Application.History;

public interface IHistoryService
{
    Task<HistoryItem> MarkSeenAsync(int userId, MarkSeenRequest request);
    Task<List<HistoryItem>> GetHistoryAsync(int userId);
}
