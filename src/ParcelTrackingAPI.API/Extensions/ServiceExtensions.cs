using FluentValidation;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using ParcelTrackingAPI.Application.Interfaces;
using ParcelTrackingAPI.Application.Services;
using ParcelTrackingAPI.Application.Validators;
using ParcelTrackingAPI.Infrastructure.Data;

namespace ParcelTrackingAPI.API.Extensions;

public static class ServiceExtensions
{
    public static IServiceCollection AddApplicationServices(this IServiceCollection services)
    {
        services.AddScoped<IAddressService, AddressService>();
        services.AddScoped<IDeliveryEstimationService, EstimatedDeliveryService>();
        services.AddScoped<ParcelService>();
        services.AddScoped<TrackingEventService>();
        services.AddScoped<DeliveryService>();
        services.AddScoped<IAnalyticsService, AnalyticsService>();

        services.AddValidatorsFromAssemblyContaining<CreateAddressValidator>();

        return services;
    }

    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddDbContext<AppDbContext>(options =>
            options.UseNpgsql(configuration.GetConnectionString("DefaultConnection")));

        services.AddScoped<IApplicationDbContext>(sp => sp.GetRequiredService<AppDbContext>());

        services.AddMemoryCache();

        return services;
    }
}
