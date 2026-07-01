using AlbaraaBooking.Domain.Bookings;
using AlbaraaBooking.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace AlbaraaBooking.Infrastructure;

public static class DependencyInjection
{
    /// <summary>
    /// Registers the SQLite-backed persistence for bookings.
    /// </summary>
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        string connectionString)
    {
        services.AddDbContext<BookingDbContext>(options =>
            options.UseSqlite(connectionString));

        services.AddScoped<IBookingRepository, EfBookingRepository>();

        return services;
    }
}
