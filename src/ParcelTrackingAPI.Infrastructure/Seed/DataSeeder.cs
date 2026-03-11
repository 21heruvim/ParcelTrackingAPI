using Bogus;
using Microsoft.EntityFrameworkCore;
using ParcelTrackingAPI.Domain.Entities;
using ParcelTrackingAPI.Domain.Enums;
using ParcelTrackingAPI.Infrastructure.Data;

namespace ParcelTrackingAPI.Infrastructure.Seed;

public static class DataSeeder
{
    public static async Task SeedAsync(AppDbContext db)
    {
        if (await db.Parcels.AnyAsync()) return;

        Randomizer.Seed = new Random(42);
        var faker = new Faker("en");

        // Generate addresses
        var countryCodes = new[] { "US", "DE", "FR", "GB", "CA", "AU" };
        var addressFaker = new Faker<Address>()
            .RuleFor(a => a.Id, _ => Guid.NewGuid())
            .RuleFor(a => a.Street1, f => f.Address.StreetAddress())
            .RuleFor(a => a.Street2, f => f.Random.Bool(0.3f) ? f.Address.SecondaryAddress() : null)
            .RuleFor(a => a.City, f => f.Address.City())
            .RuleFor(a => a.State, f => f.Address.State())
            .RuleFor(a => a.CountryCode, f => f.PickRandom(countryCodes))
            .RuleFor(a => a.PostalCode, f => f.Address.ZipCode())
            .RuleFor(a => a.IsResidential, f => f.Random.Bool())
            .RuleFor(a => a.ContactName, f => f.Name.FullName())
            .RuleFor(a => a.CompanyName, f => f.Random.Bool(0.4f) ? f.Company.CompanyName() : null)
            .RuleFor(a => a.Phone, f => f.Phone.PhoneNumber("##########"))
            .RuleFor(a => a.Email, f => f.Random.Bool(0.6f) ? f.Internet.Email() : null)
            .RuleFor(a => a.CreatedAt, f => f.Date.Past(1).ToUniversalTime())
            .RuleFor(a => a.UpdatedAt, (f, a) => a.CreatedAt);

        var addresses = addressFaker.Generate(50);
        await db.Addresses.AddRangeAsync(addresses);

        // Generate 30 watchers
        var watcherFaker = new Faker<ParcelWatcher>()
            .RuleFor(w => w.Id, _ => Guid.NewGuid())
            .RuleFor(w => w.Email, f => f.Internet.Email())
            .RuleFor(w => w.Name, f => f.Random.Bool(0.7f) ? f.Name.FullName() : null)
            .RuleFor(w => w.CreatedAt, f => f.Date.Past(1).ToUniversalTime());

        var watchers = watcherFaker.Generate(30);
        await db.ParcelWatchers.AddRangeAsync(watchers);

        var serviceTypes = Enum.GetValues<ServiceType>();
        var weightUnits = new[] { WeightUnit.Kg, WeightUnit.Lb };
        var dimUnits = new[] { DimensionUnit.Cm, DimensionUnit.In };

        // HS codes pool
        var hsCodes = new[] { "8471.30", "6204.62", "3304.99", "9503.00", "8517.12", "4202.12", "6403.99", "9401.61" };

        var parcels = new List<Parcel>();
        var trackingEvents = new List<TrackingEvent>();
        var confirmations = new List<DeliveryConfirmation>();
        var contentItems = new List<ParcelContentItem>();

        var usedTrackingNumbers = new HashSet<string>();

        const string Chars = "ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789";
        string GenerateTrackingNumber()
        {
            string tn;
            do
            {
                var chars = new char[12];
                for (var i = 0; i < chars.Length; i++)
                    chars[i] = Chars[Random.Shared.Next(Chars.Length)];
                tn = "PKT" + new string(chars);
            } while (!usedTrackingNumbers.Add(tn));
            return tn;
        }

        for (var i = 0; i < 200; i++)
        {
            var shipper = faker.PickRandom(addresses);
            var recipient = faker.PickRandom(addresses.Where(a => a.Id != shipper.Id).ToList());

            var serviceType = faker.PickRandom(serviceTypes);
            var weightUnit = faker.PickRandom(weightUnits);
            var dimUnit = faker.PickRandom(dimUnits);
            var createdAt = faker.Date.Past(1).ToUniversalTime();

            var daysOld = (DateTime.UtcNow - createdAt).TotalDays;
            var status = daysOld switch
            {
                > 14 => faker.PickRandom(ParcelStatus.Delivered, ParcelStatus.Returned),
                > 7 => faker.PickRandom(ParcelStatus.Delivered, ParcelStatus.OutForDelivery, ParcelStatus.Exception),
                > 3 => faker.PickRandom(ParcelStatus.InTransit, ParcelStatus.OutForDelivery),
                > 1 => faker.PickRandom(ParcelStatus.PickedUp, ParcelStatus.InTransit),
                _ => faker.PickRandom(ParcelStatus.LabelCreated, ParcelStatus.PickedUp)
            };

            var baseDays = serviceType switch
            {
                ServiceType.Overnight => 1,
                ServiceType.Express => 2,
                ServiceType.Standard => 5,
                ServiceType.Economy => 7,
                _ => 5
            };

            var parcel = new Parcel
            {
                Id = Guid.NewGuid(),
                TrackingNumber = GenerateTrackingNumber(),
                Status = status,
                ServiceType = serviceType,
                Weight = Math.Round((decimal)faker.Random.Double(0.5, 50), 2),
                WeightUnit = weightUnit,
                Length = Math.Round((decimal)faker.Random.Double(5, 150), 2),
                Width = Math.Round((decimal)faker.Random.Double(5, 100), 2),
                Height = Math.Round((decimal)faker.Random.Double(5, 100), 2),
                DimensionUnit = dimUnit,
                ShipperAddressId = shipper.Id,
                RecipientAddressId = recipient.Id,
                Description = faker.Commerce.ProductName(),
                DeclaredValue = faker.Random.Bool(0.7f) ? Math.Round((decimal)faker.Random.Double(10, 5000), 2) : null,
                Currency = "USD",
                DeliveryAttempts = 0,
                EstimatedDeliveryDate = createdAt.Date.AddDays(baseDays),
                CreatedAt = createdAt,
                UpdatedAt = createdAt
            };

            parcels.Add(parcel);

            // Generate tracking event chain
            var eventTime = createdAt;
            trackingEvents.Add(new TrackingEvent
            {
                Id = Guid.NewGuid(),
                ParcelId = parcel.Id,
                EventType = EventType.LabelCreated,
                Timestamp = eventTime,
                Description = "Shipping label created.",
                LocationCity = shipper.City,
                LocationState = shipper.State,
                LocationCountry = shipper.CountryCode
            });

            var eventChain = GetEventChain(status);
            foreach (var et in eventChain.Skip(1))
            {
                eventTime = eventTime.AddHours(faker.Random.Int(2, 24));
                var isDestination = et == EventType.Delivered || et == EventType.OutForDelivery
                    || et == EventType.DeliveryAttempted || et == EventType.Exception;

                trackingEvents.Add(new TrackingEvent
                {
                    Id = Guid.NewGuid(),
                    ParcelId = parcel.Id,
                    EventType = et,
                    Timestamp = eventTime,
                    Description = GetEventDescription(et),
                    LocationCity = isDestination ? recipient.City : faker.Address.City(),
                    LocationState = isDestination ? recipient.State : faker.Address.State(),
                    LocationCountry = isDestination ? recipient.CountryCode : faker.PickRandom(countryCodes)
                });

                if (et == EventType.DeliveryAttempted || et == EventType.Exception)
                    parcel.DeliveryAttempts++;
            }

            parcel.UpdatedAt = eventTime;

            // Add delivery confirmation for delivered parcels
            if (status == ParcelStatus.Delivered)
            {
                parcel.ActualDeliveryDate = eventTime;
                confirmations.Add(new DeliveryConfirmation
                {
                    Id = Guid.NewGuid(),
                    ParcelId = parcel.Id,
                    ReceivedBy = faker.Name.FullName(),
                    SignatureImage = faker.Random.Bool(0.6f)
                        ? Convert.ToBase64String(faker.Random.Bytes(32))
                        : null,
                    DeliveryLocation = faker.Random.Bool(0.5f)
                        ? faker.PickRandom("Front door", "Mail room", "Neighbor", "Reception desk")
                        : null,
                    DeliveredAt = eventTime,
                    CreatedAt = eventTime
                });
            }

            // Add 1-3 content items per parcel
            var itemCount = faker.Random.Int(1, 3);
            for (var j = 0; j < itemCount; j++)
            {
                contentItems.Add(new ParcelContentItem
                {
                    Id = Guid.NewGuid(),
                    ParcelId = parcel.Id,
                    HsCode = faker.PickRandom(hsCodes),
                    Description = faker.Commerce.ProductName(),
                    Quantity = faker.Random.Int(1, 10),
                    UnitValue = Math.Round((decimal)faker.Random.Double(5, 500), 2),
                    Currency = "USD",
                    Weight = Math.Round((decimal)faker.Random.Double(0.1, 10), 2),
                    WeightUnit = weightUnit,
                    CountryOfOrigin = faker.PickRandom(countryCodes)
                });
            }
        }

        await db.Parcels.AddRangeAsync(parcels);
        await db.TrackingEvents.AddRangeAsync(trackingEvents);
        await db.DeliveryConfirmations.AddRangeAsync(confirmations);
        await db.ParcelContentItems.AddRangeAsync(contentItems);

        await db.SaveChangesAsync();
    }

    private static List<EventType> GetEventChain(ParcelStatus targetStatus) => targetStatus switch
    {
        ParcelStatus.LabelCreated => [EventType.LabelCreated],
        ParcelStatus.PickedUp => [EventType.LabelCreated, EventType.PickedUp],
        ParcelStatus.InTransit => [EventType.LabelCreated, EventType.PickedUp, EventType.InTransit],
        ParcelStatus.OutForDelivery => [EventType.LabelCreated, EventType.PickedUp, EventType.InTransit, EventType.OutForDelivery],
        ParcelStatus.Exception => [EventType.LabelCreated, EventType.PickedUp, EventType.InTransit, EventType.OutForDelivery, EventType.Exception],
        ParcelStatus.Delivered => [EventType.LabelCreated, EventType.PickedUp, EventType.InTransit, EventType.OutForDelivery, EventType.Delivered],
        ParcelStatus.Returned => [EventType.LabelCreated, EventType.PickedUp, EventType.InTransit, EventType.OutForDelivery, EventType.Exception, EventType.Returned],
        _ => [EventType.LabelCreated]
    };

    private static string GetEventDescription(EventType eventType) => eventType switch
    {
        EventType.LabelCreated => "Shipping label created.",
        EventType.PickedUp => "Parcel picked up by carrier.",
        EventType.ArrivedAtFacility => "Parcel arrived at sorting facility.",
        EventType.DepartedFacility => "Parcel departed from sorting facility.",
        EventType.InTransit => "Parcel is in transit to destination.",
        EventType.OutForDelivery => "Parcel is out for delivery.",
        EventType.Delivered => "Parcel delivered successfully.",
        EventType.DeliveryAttempted => "Delivery attempted. Recipient unavailable.",
        EventType.Exception => "Exception reported during delivery process.",
        EventType.Returned => "Parcel returned to sender after failed delivery attempts.",
        EventType.AddressCorrection => "Address corrected.",
        EventType.CustomsClearance => "Parcel cleared customs.",
        EventType.HeldAtFacility => "Parcel held at facility.",
        _ => eventType.ToString()
    };
}
