using Microsoft.EntityFrameworkCore;
using ParcelTrackingAPI.Application.DTOs.Addresses;
using ParcelTrackingAPI.Application.DTOs.Common;
using ParcelTrackingAPI.Application.DTOs.Parcels;
using ParcelTrackingAPI.Application.Interfaces;
using ParcelTrackingAPI.Application.StateMachine;
using ParcelTrackingAPI.Domain.Entities;
using ParcelTrackingAPI.Domain.Enums;

namespace ParcelTrackingAPI.Application.Services;

public class ParcelService(IApplicationDbContext db, IDeliveryEstimationService eddService)
{
    public async Task<PagedResult<ParcelDto>> GetAllAsync(ParcelQueryParams query, CancellationToken ct = default)
    {
        var q = db.Parcels
            .Include(p => p.ShipperAddress)
            .Include(p => p.RecipientAddress)
            .Include(p => p.ContentItems)
            .AsQueryable();

        // Filtering
        if (!string.IsNullOrWhiteSpace(query.Status) && Enum.TryParse<ParcelStatus>(query.Status, true, out var status))
            q = q.Where(p => p.Status == status);

        if (query.ServiceType.HasValue)
            q = q.Where(p => p.ServiceType == query.ServiceType.Value);

        if (query.ShipperAddressId.HasValue)
            q = q.Where(p => p.ShipperAddressId == query.ShipperAddressId.Value);

        if (query.RecipientAddressId.HasValue)
            q = q.Where(p => p.RecipientAddressId == query.RecipientAddressId.Value);

        if (query.CreatedFrom.HasValue)
            q = q.Where(p => p.CreatedAt >= query.CreatedFrom.Value);

        if (query.CreatedTo.HasValue)
            q = q.Where(p => p.CreatedAt <= query.CreatedTo.Value);

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var search = query.Search.ToLower();
            q = q.Where(p =>
                p.TrackingNumber.ToLower().Contains(search) ||
                p.ShipperAddress.City.ToLower().Contains(search) ||
                p.RecipientAddress.City.ToLower().Contains(search));
        }

        // Count before applying cursor (total matching records, not remaining)
        var totalCount = await q.CountAsync(ct);

        // Sorting — always with Id tiebreaker for deterministic cursor positioning
        q = (query.SortBy?.ToLower(), query.SortDescending) switch
        {
            ("estimateddeliverydate", true)  => q.OrderByDescending(p => p.EstimatedDeliveryDate).ThenByDescending(p => p.Id),
            ("estimateddeliverydate", false) => q.OrderBy(p => p.EstimatedDeliveryDate).ThenBy(p => p.Id),
            ("status", true)                 => q.OrderByDescending(p => p.Status).ThenByDescending(p => p.Id),
            ("status", false)                => q.OrderBy(p => p.Status).ThenBy(p => p.Id),
            ("createdat", false)             => q.OrderBy(p => p.CreatedAt).ThenBy(p => p.Id),
            _                                => q.OrderByDescending(p => p.CreatedAt).ThenByDescending(p => p.Id)
        };

        // Cursor: decode "createdAt|id", apply WHERE with tiebreaker
        if (!string.IsNullOrWhiteSpace(query.Cursor))
        {
            try
            {
                var raw = System.Text.Encoding.UTF8.GetString(Convert.FromBase64String(query.Cursor));
                var parts = raw.Split('|');
                var cursorDate = DateTime.Parse(parts[0], null, System.Globalization.DateTimeStyles.RoundtripKind);
                var cursorId = Guid.Parse(parts[1]);

                q = query.SortDescending
                    ? q.Where(p => p.CreatedAt < cursorDate || (p.CreatedAt == cursorDate && p.Id.CompareTo(cursorId) < 0))
                    : q.Where(p => p.CreatedAt > cursorDate || (p.CreatedAt == cursorDate && p.Id.CompareTo(cursorId) > 0));
            }
            catch
            {
                // Invalid cursor — fall back to first page
            }
        }

        var pageSize = Math.Clamp(query.PageSize, 1, 100);
        var items = await q.Take(pageSize + 1).ToListAsync(ct);

        var hasNextPage = items.Count > pageSize;
        if (hasNextPage) items.RemoveAt(items.Count - 1);

        string? nextCursor = null;
        if (hasNextPage)
        {
            var last = items[^1];
            nextCursor = Convert.ToBase64String(
                System.Text.Encoding.UTF8.GetBytes($"{last.CreatedAt:O}|{last.Id}"));
        }

        return new PagedResult<ParcelDto>
        {
            Items = items.Select(MapToDto).ToList(),
            TotalCount = totalCount,
            PageSize = pageSize,
            Cursor = query.Cursor,
            NextCursor = nextCursor
        };
    }

    public async Task<ParcelDto?> GetByIdAsync(Guid id, CancellationToken ct = default)
    {
        var parcel = await db.Parcels
            .Include(p => p.ShipperAddress)
            .Include(p => p.RecipientAddress)
            .Include(p => p.ContentItems)
            .FirstOrDefaultAsync(p => p.Id == id, ct);

        return parcel is null ? null : MapToDto(parcel);
    }

    public async Task<ParcelDto?> GetByTrackingNumberAsync(string trackingNumber, CancellationToken ct = default)
    {
        var parcel = await db.Parcels
            .Include(p => p.ShipperAddress)
            .Include(p => p.RecipientAddress)
            .Include(p => p.ContentItems)
            .FirstOrDefaultAsync(p => p.TrackingNumber == trackingNumber, ct);

        return parcel is null ? null : MapToDto(parcel);
    }

    public async Task<Parcel?> GetEntityByTrackingNumberAsync(string trackingNumber, CancellationToken ct = default)
    {
        return await db.Parcels
            .Include(p => p.ShipperAddress)
            .Include(p => p.RecipientAddress)
            .FirstOrDefaultAsync(p => p.TrackingNumber == trackingNumber, ct);
    }

    public async Task<ParcelDto> RegisterAsync(RegisterParcelRequest request, CancellationToken ct = default)
    {
        if (!Enum.TryParse<ServiceType>(request.ServiceType, true, out var serviceType))
            throw new ArgumentException($"Invalid service type: {request.ServiceType}");

        if (!Enum.TryParse<WeightUnit>(request.WeightUnit, true, out var weightUnit))
            throw new ArgumentException($"Invalid weight unit: {request.WeightUnit}");

        if (!Enum.TryParse<DimensionUnit>(request.DimensionUnit, true, out var dimensionUnit))
            throw new ArgumentException($"Invalid dimension unit: {request.DimensionUnit}");

        var trackingNumber = TrackingNumberGenerator.Generate(
            tn => db.Parcels.Any(p => p.TrackingNumber == tn));

        var parcel = new Parcel
        {
            Id = Guid.NewGuid(),
            TrackingNumber = trackingNumber,
            Status = ParcelStatus.LabelCreated,
            ServiceType = serviceType,
            Weight = request.Weight,
            WeightUnit = weightUnit,
            Length = request.Length,
            Width = request.Width,
            Height = request.Height,
            DimensionUnit = dimensionUnit,
            ShipperAddressId = request.ShipperAddressId,
            RecipientAddressId = request.RecipientAddressId,
            Description = request.Description,
            DeclaredValue = request.DeclaredValue,
            Currency = request.Currency ?? "USD",
            DeliveryAttempts = 0,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        // Calculate initial EDD
        var shipper = await db.Addresses.FindAsync([request.ShipperAddressId], ct);
        var recipient = await db.Addresses.FindAsync([request.RecipientAddressId], ct);
        if (shipper is not null && recipient is not null)
        {
            var edd = eddService.Calculate(parcel, shipper, recipient);
            parcel.EstimatedDeliveryDate = edd.LatestDelivery.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
        }

        db.Parcels.Add(parcel);

        // Initial tracking event
        db.TrackingEvents.Add(new TrackingEvent
        {
            Id = Guid.NewGuid(),
            ParcelId = parcel.Id,
            EventType = EventType.LabelCreated,
            Timestamp = DateTime.UtcNow,
            Description = "Shipping label created.",
            LocationCity = shipper?.City
        });

        // Add content items
        foreach (var item in request.ContentItems)
        {
            if (!Enum.TryParse<WeightUnit>(item.WeightUnit, true, out var itemWeightUnit))
                itemWeightUnit = WeightUnit.Kg;

            db.ParcelContentItems.Add(new ParcelContentItem
            {
                Id = Guid.NewGuid(),
                ParcelId = parcel.Id,
                HsCode = item.HsCode,
                Description = item.Description,
                Quantity = item.Quantity,
                UnitValue = item.UnitValue,
                Currency = item.Currency,
                Weight = item.Weight,
                WeightUnit = itemWeightUnit,
                CountryOfOrigin = item.CountryOfOrigin
            });
        }

        await db.SaveChangesAsync(ct);

        return (await GetByIdAsync(parcel.Id, ct))!;
    }

    public async Task<ParcelDto?> UpdateStatusAsync(Guid id, UpdateParcelStatusRequest request, CancellationToken ct = default)
    {
        if (!Enum.TryParse<ParcelStatus>(request.Status, true, out var newStatus))
            throw new ArgumentException($"Invalid status: {request.Status}");

        var parcel = await db.Parcels
            .Include(p => p.ShipperAddress)
            .Include(p => p.RecipientAddress)
            .Include(p => p.ContentItems)
            .FirstOrDefaultAsync(p => p.Id == id, ct);

        if (parcel is null) return null;

        ParcelStateMachine.ValidateTransition(parcel.Status, newStatus);

        parcel.Status = newStatus;
        parcel.UpdatedAt = DateTime.UtcNow;

        var eventType = MapStatusToEventType(newStatus);

        db.TrackingEvents.Add(new TrackingEvent
        {
            Id = Guid.NewGuid(),
            ParcelId = parcel.Id,
            EventType = eventType,
            Timestamp = DateTime.UtcNow,
            Description = request.Notes ?? GetDefaultDescription(newStatus),
            LocationCity = parcel.RecipientAddress.City
        });

        await db.SaveChangesAsync(ct);
        return MapToDto(parcel);
    }

    private static EventType MapStatusToEventType(ParcelStatus status) => status switch
    {
        ParcelStatus.LabelCreated => EventType.LabelCreated,
        ParcelStatus.PickedUp => EventType.PickedUp,
        ParcelStatus.InTransit => EventType.InTransit,
        ParcelStatus.OutForDelivery => EventType.OutForDelivery,
        ParcelStatus.Delivered => EventType.Delivered,
        ParcelStatus.Exception => EventType.Exception,
        ParcelStatus.Returned => EventType.Returned,
        _ => EventType.InTransit
    };

    private static string GetDefaultDescription(ParcelStatus status) => status switch
    {
        ParcelStatus.PickedUp => "Parcel picked up by carrier.",
        ParcelStatus.InTransit => "Parcel is in transit.",
        ParcelStatus.OutForDelivery => "Parcel is out for delivery.",
        ParcelStatus.Delivered => "Parcel delivered successfully.",
        ParcelStatus.Exception => "Exception reported during delivery.",
        ParcelStatus.Returned => "Parcel returned to sender.",
        _ => status.ToString()
    };

    public async Task<IReadOnlyList<ParcelDto>> GetExceptionsAsync(CancellationToken ct = default)
    {
        var parcels = await db.Parcels
            .Include(p => p.ShipperAddress)
            .Include(p => p.RecipientAddress)
            .Include(p => p.ContentItems)
            .Where(p => p.Status == ParcelStatus.Exception)
            .OrderByDescending(p => p.UpdatedAt)
            .ToListAsync(ct);

        return parcels.Select(MapToDto).ToList();
    }

    public static ParcelDto MapToDto(Parcel p) => new()
    {
        Id = p.Id,
        TrackingNumber = p.TrackingNumber,
        Status = p.Status.ToString(),
        ServiceType = p.ServiceType.ToString(),
        Weight = p.Weight,
        WeightUnit = p.WeightUnit.ToString(),
        Length = p.Length,
        Width = p.Width,
        Height = p.Height,
        DimensionUnit = p.DimensionUnit.ToString(),
        Description = p.Description,
        DeclaredValue = p.DeclaredValue,
        Currency = p.Currency,
        DeliveryAttempts = p.DeliveryAttempts,
        EstimatedDeliveryDate = p.EstimatedDeliveryDate,
        DaysInTransit = p.ActualDeliveryDate.HasValue
            ? (int)(p.ActualDeliveryDate.Value - p.CreatedAt).TotalDays
            : (p.Status != ParcelStatus.LabelCreated)
                ? (int)(DateTime.UtcNow - p.CreatedAt).TotalDays
                : null,
        IsDelivered = p.Status == ParcelStatus.Delivered,
        ShipperAddress = MapAddress(p.ShipperAddress),
        RecipientAddress = MapAddress(p.RecipientAddress),
        ContentItems = p.ContentItems.Select(MapContentItemToDto).ToList(),
        CreatedAt = p.CreatedAt,
        UpdatedAt = p.UpdatedAt
    };

    private static AddressDto MapAddress(Address a) => new()
    {
        Id = a.Id,
        Street1 = a.Street1,
        Street2 = a.Street2,
        City = a.City,
        State = a.State,
        PostalCode = a.PostalCode,
        CountryCode = a.CountryCode,
        IsResidential = a.IsResidential,
        ContactName = a.ContactName,
        CompanyName = a.CompanyName,
        Phone = a.Phone,
        Email = a.Email,
        CreatedAt = a.CreatedAt,
        UpdatedAt = a.UpdatedAt
    };

    private static ParcelContentItemDto MapContentItemToDto(ParcelContentItem c) => new()
    {
        Id = c.Id,
        ParcelId = c.ParcelId,
        HsCode = c.HsCode,
        Description = c.Description,
        Quantity = c.Quantity,
        UnitValue = c.UnitValue,
        Currency = c.Currency,
        Weight = c.Weight,
        WeightUnit = c.WeightUnit.ToString(),
        CountryOfOrigin = c.CountryOfOrigin
    };
}
