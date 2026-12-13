namespace Booking.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplicationServices(this IServiceCollection services, IConfiguration configuration)
    {
        // assembly đang viết code này chính là Booking.Application => Booking.Application.dll 
        //Assembly là gì? Là đơn vị biên dịch của.NET: một file .dll hoặc .exe
        //sau khi build. Mỗi project thường ra một assembly, ví dụ Booking.Application.dll.
        var assembly = Assembly.GetExecutingAssembly();

        services.AddMediatR(cfg =>
        {
            cfg.RegisterServicesFromAssemblies(assembly);
            cfg.AddOpenBehavior(typeof(LoggingBehavior<,>));
            cfg.AddOpenBehavior(typeof(ValidationBehavior<,>));
        });

        services.AddValidatorsFromAssembly(assembly);

        // Domain thuần logic (stateless -> Singleton là chuẩn bài)
        services.AddSingleton<RefundPolicyService>();
        services.AddSingleton(TimeProvider.System);

        // Quét và đăng ký SeatCheckoutEventHandler tự động kết nối với RabbitMQ
        services.AddMessageBroker(configuration, assembly);

        return services;
    }
}