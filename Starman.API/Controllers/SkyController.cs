using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Starman.Application.Sky;
using Starman.Application.History;
using System.Security.Claims;

namespace Starman.API.Controllers;

[ApiController]
[Authorize]
public class SkyController(ISkyService sky, ISkyForecastService forecast, IHistoryService history) : ControllerBase
{
    [HttpGet("/sky")]
    public async Task<ActionResult<SkyResponse>> GetSky(
        [FromQuery] double latitude,
        [FromQuery] double longitude,
        [FromQuery] double elevation = 0)
    {
        var name = User.FindFirst(ClaimTypes.Name)?.Value ?? "Amigo";
        var res = await sky.GetSkyAsync(latitude, longitude, elevation, name);
        return Ok(res);
    }

    [HttpGet("/sky/forecast")]
    public async Task<ActionResult<SkyForecastResponse>> GetForecast(
        [FromQuery] double latitude,
        [FromQuery] double longitude,
        [FromQuery] double elevation = 0)
    {
        var res = await forecast.GetForecastAsync(latitude, longitude, elevation);
        return Ok(res);
    }

    [HttpPost("/sky/history")]
    public async Task<ActionResult<HistoryItem>> MarkSeen([FromBody] MarkSeenRequest request)
    {
        var res = await history.MarkSeenAsync(CurrentUserId(), request);
        return Ok(res);
    }

    [HttpGet("/sky/history")]
    public async Task<ActionResult<List<HistoryItem>>> GetHistory()
    {
        var res = await history.GetHistoryAsync(CurrentUserId());
        return Ok(res);
    }

    private int CurrentUserId() =>
        int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);
}
