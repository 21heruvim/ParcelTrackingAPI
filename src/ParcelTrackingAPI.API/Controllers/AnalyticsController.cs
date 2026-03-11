using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Caching.Memory;
using ParcelTrackingAPI.Application.DTOs.Analytics;
using ParcelTrackingAPI.Application.Services;

namespace ParcelTrackingAPI.API.Controllers;

/// <summary>Parcel analytics and reporting</summary>
[ApiController]
[Route("api/v1/[controller]")]
[EnableRateLimiting("fixed")]
[Authorize]
public class AnalyticsController(IAnalyticsService analyticsService, IMemoryCache cache) : ControllerBase
{
    private static readonly TimeSpan CacheTtl = TimeSpan.FromMinutes(5);

    /// <summary>Get delivery statistics summary</summary>
    /// <response code="200">Delivery stats</response>
    [HttpGet("delivery-stats")]
    [ResponseCache(CacheProfileName = "Analytics")]
    [ProducesResponseType(typeof(AnalyticsSummaryDto), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetDeliveryStats(
        [FromQuery] DateTime? from,
        [FromQuery] DateTime? to,
        CancellationToken ct)
    {
        var cacheKey = $"analytics:delivery-stats:{from:yyyyMMdd}:{to:yyyyMMdd}";

        if (!cache.TryGetValue(cacheKey, out AnalyticsSummaryDto? summary))
        {
            summary = await analyticsService.GetSummaryAsync(from, to, ct);
            cache.Set(cacheKey, summary, CacheTtl);
        }

        return Ok(summary);
    }

    /// <summary>Get daily parcel statistics</summary>
    [HttpGet("daily")]
    [ResponseCache(CacheProfileName = "RealTime")]
    [ProducesResponseType(typeof(IReadOnlyList<DailyAnalyticsDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> GetDaily(
        [FromQuery] DateTime? from,
        [FromQuery] DateTime? to,
        CancellationToken ct)
    {
        var fromDate = from ?? DateTime.UtcNow.AddDays(-30);
        var toDate = to ?? DateTime.UtcNow;

        if (fromDate > toDate)
            return BadRequest(new ProblemDetails
            {
                Title = "Bad Request",
                Detail = "'from' date must be before 'to' date.",
                Status = StatusCodes.Status400BadRequest
            });

        if ((toDate - fromDate).TotalDays > 365)
            return BadRequest(new ProblemDetails
            {
                Title = "Bad Request",
                Detail = "Date range cannot exceed 365 days.",
                Status = StatusCodes.Status400BadRequest
            });

        var cacheKey = $"analytics:daily:{fromDate:yyyyMMdd}:{toDate:yyyyMMdd}";

        if (!cache.TryGetValue(cacheKey, out IReadOnlyList<DailyAnalyticsDto>? daily))
        {
            daily = await analyticsService.GetDailyAsync(fromDate, toDate, ct);
            cache.Set(cacheKey, daily, CacheTtl);
        }

        return Ok(daily);
    }

    /// <summary>Get delivery performance metrics</summary>
    [HttpGet("performance")]
    [ResponseCache(CacheProfileName = "Analytics")]
    [ProducesResponseType(typeof(PerformanceAnalyticsDto), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetPerformance(CancellationToken ct)
    {
        const string cacheKey = "analytics:performance";

        if (!cache.TryGetValue(cacheKey, out PerformanceAnalyticsDto? performance))
        {
            performance = await analyticsService.GetPerformanceAsync(ct);
            cache.Set(cacheKey, performance, CacheTtl);
        }

        return Ok(performance);
    }

    /// <summary>Get top exception reasons with counts</summary>
    [HttpGet("exception-reasons")]
    [ResponseCache(CacheProfileName = "Analytics")]
    [ProducesResponseType(typeof(IReadOnlyList<ExceptionReasonSummaryDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetExceptionReasons(CancellationToken ct)
    {
        var result = await analyticsService.GetExceptionReasonsAsync(ct);
        return Ok(result);
    }

    /// <summary>Get parcel count and average delivery time per service type</summary>
    [HttpGet("service-breakdown")]
    [ResponseCache(CacheProfileName = "Analytics")]
    [ProducesResponseType(typeof(IReadOnlyList<ServiceBreakdownDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetServiceBreakdown(CancellationToken ct)
    {
        var result = await analyticsService.GetServiceBreakdownAsync(ct);
        return Ok(result);
    }

    /// <summary>Get real-time status pipeline snapshot</summary>
    [HttpGet("pipeline")]
    [ResponseCache(CacheProfileName = "RealTime")]
    [ProducesResponseType(typeof(IReadOnlyDictionary<string, int>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetPipeline(CancellationToken ct)
    {
        var result = await analyticsService.GetPipelineAsync(ct);
        return Ok(result);
    }
}
