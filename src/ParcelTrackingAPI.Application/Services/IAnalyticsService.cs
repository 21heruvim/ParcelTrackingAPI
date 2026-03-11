using ParcelTrackingAPI.Application.DTOs.Analytics;

namespace ParcelTrackingAPI.Application.Services;

public interface IAnalyticsService
{
    Task<AnalyticsSummaryDto> GetSummaryAsync(DateTime? from = null, DateTime? to = null, CancellationToken ct = default);
    Task<IReadOnlyList<DailyAnalyticsDto>> GetDailyAsync(DateTime from, DateTime to, CancellationToken ct = default);
    Task<PerformanceAnalyticsDto> GetPerformanceAsync(CancellationToken ct = default);
    Task<IReadOnlyList<ExceptionReasonSummaryDto>> GetExceptionReasonsAsync(CancellationToken ct = default);
    Task<IReadOnlyList<ServiceBreakdownDto>> GetServiceBreakdownAsync(CancellationToken ct = default);
    Task<IReadOnlyDictionary<string, int>> GetPipelineAsync(CancellationToken ct = default);
}
