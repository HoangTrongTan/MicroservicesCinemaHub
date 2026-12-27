namespace BuildingBlocks.Messaging.MassTransit;

public static class Extensions
{
    public static IServiceCollection AddMessageBroker(
        this IServiceCollection services, 
        IConfiguration configuration, 
        Assembly? assembly = null,
        // tham số kiểu delegate(hàm callback) để bên ngoài có thể cấu hình MassTransit
        Action<IBusRegistrationConfigurator>? configureBus = null)
    {
        services.AddMassTransit(config =>
        {
            config.SetKebabCaseEndpointNameFormatter(); // vd: SeatCheckoutConsumer => seat-checkout

            if (assembly != null)
            {
                config.AddConsumers(assembly);
            }

            // 🔥 Mở rộng O trong SOLID: Service dùng EFCore tự bơm Outbox vào đây
            configureBus?.Invoke(config);

            config.UsingRabbitMq((context, configurator) =>
            {
                configurator.Host(new Uri(configuration["MessageBroker:Host"]!), host =>
                {
                    host.Username(configuration["MessageBroker:UserName"]!);
                    host.Password(configuration["MessageBroker:Password"]!);
                });

                configurator.UsePublishMessageScheduler();

                // Nó sẽ tự động kết nối lên RabbitMq, tạo Queue theo tên chuẩn kebab-case,
                // và thực hiện binding giữa exchange với Queue tương ứng cho tất cả các Consumer vừa quét ở bước 3
                configurator.ConfigureEndpoints(context); 
            });
        });

        return services;
    }
}
