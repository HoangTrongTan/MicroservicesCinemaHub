using BuildingBlocks.Security;

namespace Booking.API;

public static class DependencyInjection
{
    public static IServiceCollection AddApiServices(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddCinemaHubAuth(configuration);

        services.AddCarter();

        services.AddExceptionHandler<BookingExceptionHandler>();
        services.AddExceptionHandler<CustomExceptionHandler>();
        services.AddProblemDetails();

        services.AddHealthChecks()
            .AddNpgSql(configuration.GetConnectionString("BookingDb")!);

        return services;
    }

    public static WebApplication UseApiServices(this WebApplication app)
    {
        app.UseExceptionHandler(opt => { });

        app.UseAuthentication();
        app.UseAuthorization();


        app.MapCarter();

        app.UseHealthChecks("/health", new HealthCheckOptions
        {
            ResponseWriter = UIResponseWriter.WriteHealthCheckUIResponse
        });

        return app;
    }
}