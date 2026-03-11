using Microsoft.EntityFrameworkCore;
using ParcelTrackingAPI.Application.DTOs.Analytics;
using ParcelTrackingAPI.Application.Interfaces;
using ParcelTrackingAPI.Domain.Enums;

namespace ParcelTrackingAPI.Application.Services;

public class AnalyticsService(IApplicationDbContext db) : IAnalyticsService
{
    public async Task<AnalyticsSummaryDto> GetSummaryAsync(
        DateTime? from = null, DateTime? to = null, CancellationToken ct = default)
    {
        var q = db.Parcels.AsQueryable();
        if (from.HasValue) q = q.Where(p => p.CreatedAt >= from.Value);
        if (to.HasValue) q = q.Where(p => p.CreatedAt <= to.Value);

        var totalParcels = await q.CountAsync(ct);
        var delivered = await q.CountAsync(p => p.Status == ParcelStatus.Delivered, ct);
        var inTransit = await q.CountAsync(p => p.Status == ParcelStatus.InTransit
            || p.Status == ParcelStatus.OutForDelivery, ct);
        var exceptions = await q.CountAsync(p => p.Status == ParcelStatus.Exception, ct);

        var deliveredParcels = await db.Parcels
            .Where(p => p.Status == ParcelStatus.Delivered && p.ActualDeliveryDate.HasValue)
            .Select(p => new { p.CreatedAt, p.ActualDeliveryDate })
            .ToListAsync(ct);

        double avgDeliveryHours = 0;
        if (deliveredParcels.Count > 0)
        {
            avgDeliveryHours = deliveredParcels
                .Average(p => (p.ActualDeliveryDate!.Value - p.CreatedAt).TotalHours);
        }

        double onTimePercentage = 0;
        var withEdd = await db.Parcels
            .Where(p => p.Status == ParcelStatus.Delivered
                && p.ActualDeliveryDate.HasValue
                && p.EstimatedDeliveryDate.HasValue)
            .Select(p => new { p.ActualDeliveryDate, p.EstimatedDeliveryDate })
            .ToListAsync(ct);
        if (withEdd.Count > 0)
            onTimePercentage = Math.Round(
                withEdd.Count(p => p.ActualDeliveryDate!.Value <= p.EstimatedDeliveryDate!.Value)
                / (double)withEdd.Count * 100, 2);

        return new AnalyticsSummaryDto
        {
            TotalParcels = totalParcels,
            Delivered = delivered,
            InTransit = inTransit,
            Exceptions = exceptions,
            AverageDeliveryTimeHours = Math.Round(avgDeliveryHours, 2),
            OnTimePercentage = onTimePercentage
        };
    }

    public async Task<IReadOnlyList<DailyAnalyticsDto>> GetDailyAsync(
        DateTime from, DateTime to, CancellationToken ct = default)
    {
        var parcels = await db.Parcels
            .Where(p => p.CreatedAt >= from && p.CreatedAt <= to)
            .Select(p => new { p.CreatedAt, p.Status })
            .ToListAsync(ct);

        var exceptionEvents = await db.TrackingEvents
            .Where(e => e.EventType == EventType.Exception && e.Timestamp >= from && e.Timestamp <= to)
            .Select(e => e.Timestamp)
            .ToListAsync(ct);

        var result = new List<DailyAnalyticsDto>();
        for (var date = from.Date; date <= to.Date; date = date.AddDays(1))
        {
            var dayParcels = parcels.Where(p => p.CreatedAt.Date == date).ToList();
            var dayExceptions = exceptionEvents.Count(e => e.Date == date);

            result.Add(new DailyAnalyticsDto
            {
                Date = DateOnly.FromDateTime(date),
                Registered = dayParcels.Count,
                Delivered = dayParcels.Count(p => p.Status == ParcelStatus.Delivered),
                Exceptions = dayExceptions,
                ReturnedToSender = dayParcels.Count(p => p.Status == ParcelStatus.Returned)
            });
        }

        return result;
    }

    public async Task<PerformanceAnalyticsDto> GetPerformanceAsync(CancellationToken ct = default)
    {
        var totalParcels = await db.Parcels.CountAsync(ct);
        var deliveredCount = await db.Parcels.CountAsync(p => p.Status == ParcelStatus.Delivered, ct);
        var firstAttemptDelivered = await db.Parcels.CountAsync(
            p => p.Status == ParcelStatus.Delivered && p.DeliveryAttempts == 0, ct);

        var totalAttempts = await db.Parcels.SumAsync(p => (double)p.DeliveryAttempts, ct);

        var exceptionsByType = await db.TrackingEvents
            .Where(e => e.EventType == EventType.Exception)
            .GroupBy(e => e.EventType)
            .Select(g => new { Type = g.Key.ToString(), Count = g.Count() })
            .ToListAsync(ct);

        var deliveredParcels = await db.Parcels
            .Where(p => p.Status == ParcelStatus.Delivered)
            .Include(p => p.TrackingEvents)
            .ToListAsync(ct);

        var avgTimeByService = deliveredParcels
            .GroupBy(p => p.ServiceType)
            .ToDictionary(
                g => g.Key.ToString(),
                g =>
                {
                    var durations = g.Select(p =>
                    {
                        var events = p.TrackingEvents.ToList();
                        if (events.Count == 0) return 0.0;
                        return (events.Max(e => e.Timestamp) - events.Min(e => e.Timestamp)).TotalHours;
                    });
                    return Math.Round(durations.Average(), 2);
                });

        return new PerformanceAnalyticsDto
        {
            DeliverySuccessRate = totalParcels > 0
                ? Math.Round((double)deliveredCount / totalParcels * 100, 2) : 0,
            FirstAttemptSuccessRate = deliveredCount > 0
                ? Math.Round((double)firstAttemptDelivered / deliveredCount * 100, 2) : 0,
            AverageAttemptsPerDelivery = deliveredCount > 0
                ? Math.Round(totalAttempts / deliveredCount, 2) : 0,
            AverageExceptionsPerParcel = 0,
            ExceptionsByType = exceptionsByType.ToDictionary(x => x.Type, x => x.Count),
            AverageDeliveryTimeByService = avgTimeByService
        };
    }

    public async Task<IReadOnlyList<ExceptionReasonSummaryDto>> GetExceptionReasonsAsync(CancellationToken ct = default)
    {
        // Exception reason is stored in the Description field of Exception events
        // Group by parcel exception count as a proxy
        var exceptionCount = await db.TrackingEvents
            .Where(e => e.EventType == EventType.Exception)
            .CountAsync(ct);

        return new List<ExceptionReasonSummaryDto>
        {
            new() { Reason = "Exception", Count = exceptionCount }
        };
    }

    public async Task<IReadOnlyList<ServiceBreakdownDto>> GetServiceBreakdownAsync(CancellationToken ct = default)
    {
        var delivered = await db.Parcels
            .Where(p => p.Status == ParcelStatus.Delivered && p.ActualDeliveryDate.HasValue)
            .Select(p => new { p.ServiceType, p.CreatedAt, p.ActualDeliveryDate })
            .ToListAsync(ct);

        return Enum.GetValues<ServiceType>()
            .Select(st =>
            {
                var group = delivered.Where(p => p.ServiceType == st).ToList();
                return new ServiceBreakdownDto
                {
                    ServiceType = st.ToString(),
                    TotalParcels = group.Count,
                    AvgDeliveryDays = group.Count > 0
                        ? Math.Round(group.Average(p => (p.ActualDeliveryDate!.Value - p.CreatedAt).TotalDays), 1)
                        : 0
                };
            })
            .ToList();
    }

    public async Task<IReadOnlyDictionary<string, int>> GetPipelineAsync(CancellationToken ct = default)
    {
        var counts = await db.Parcels
            .GroupBy(p => p.Status)
            .Select(g => new { Status = g.Key.ToString(), Count = g.Count() })
            .ToListAsync(ct);

        return counts.ToDictionary(x => x.Status, x => x.Count);
    }
}
