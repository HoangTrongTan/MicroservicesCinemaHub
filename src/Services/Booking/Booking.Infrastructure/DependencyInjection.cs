namespace Booking.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructureServices(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("BookingDb")
            ?? throw new InvalidOperationException("Thiếu cấu hình ConnectionStrings:BookingDb");

        // Phải là AddScoped (không singleton) vì bên trong có inject IPublisher (scoped) -> chống captive dependance
        services.AddScoped<ISaveChangesInterceptor, DispatchDomainEventsInterceptor>();

        services.AddDbContext<ApplicationDbContext>((sp, options) =>
        {
            options.AddInterceptors(sp.GetService<ISaveChangesInterceptor>()!);
            options.UseNpgsql(connectionString, npgsql =>
                npgsql.MigrationsHistoryTable("__EFMigrationsHistory", "booking"));
        });

        services.AddScoped<IApplicationDbContext>(sp => sp.GetRequiredService<ApplicationDbContext>()); // Xin interface IApplicationDbContext thì trả về ApplicationDbContext

        //services.AddHostedService<BookingExpirationWorker>();

        // Quét consumer và đăng ký SeatCheckoutEventHandler tự động kết nối với RabbitMQ
        var applicationAssembly = typeof(Booking.Application.DependencyInjection).Assembly;

        // Bật transactional Outbox cho gửi và Inbox cho nhận của Masstransit
        //InboxState / OutboxState là bảng trong db khi đăng ký AddInboxStateEntity(), AddOutboxStateEntity() được insert, update, delete bởi MassTransit:
        services.AddMessageBroker(configuration, applicationAssembly, bus =>
        {
            // Outbox cho gửi
            // Dùng Efcore và DbContext để lưu bảng outbox
            // AddEntityFrameworkOutbox tự đăng ký 1 bgworker để quét outbox tbl
            // bgworker update/del dòng outbox thành đã sent
            bus.AddEntityFrameworkOutbox<ApplicationDbContext>(o =>
            {
                o.UsePostgres(); // báo MassTransit dùng SQL/loking kiểu Postgres
                o.QueryDelay = TimeSpan.FromSeconds(1); // Background worker quét bảng outbox message mỗi giây để gửi messgae tồn đọng
                o.UseBusOutbox(); // IPublishEndpoint.Publish, SaveChangeAsync db thực hiện trong cùng 1 transaction, 1 là done hết, 2 là có lỗi 1 trong 2 thì rollback thay vì gửi thẳng qua rabbitMq
            });

            // Inbox cho nhận
            // Khi MassTransit thấy consumer này, nó tạo queue (ví dụ seats-checkout-event-handler), rồi gọi callback với cfg là cấu hình của queue đó.
            bus.AddConfigureEndpointsCallback((context, _, cfg) =>
            {
                // AddConfigureEndpointsCallback chạy một lần có 1 thằng implement IConsumer<T> kích hoạt
                //UseEntityFrameworkOutbox(context) ở đây gắn inbox vào queue, nên mọi message đi vào queue này đều qua inbox.
                cfg.UseEntityFrameworkOutbox<ApplicationDbContext>(context); // inbox, masstransit ghi inboxState trước khi chạy consumer
                // nếu rabbitMq giao lại messageId lần 2 thì nó bỏ qua.
                // Receive endpoint của MassTransit Lắng nghe queue, lấy message ra , Inbox middleware Kiểm tra MessageId, ghi InboxState

                // Nếu consumer ném Exception, MassTransit không bỏ qua message mà thử lại
                // thử lại tối đa 4 lần, mỗi lần cách nhau:
                cfg.UseMessageRetry(r => r.Intervals(200, 500, 1000, 2000));
            });

            // bật message scheduler để phần Schedule(...) của saga thực sự hoạt động.
            bus.AddDelayedMessageScheduler();

            //đăng ký saga vào MassTransit
            bus.AddSagaStateMachine<BookingStateMachine, BookingSagaState>()
                //Chọn nơi lưu saga là EF Core(DB), thay vì InMemory hay Redis.
                .EntityFrameworkRepository(r =>
                {
                    // Optimistic: không khóa trước. Khi lưu, nếu dữ liệu đã bị người khác đổi thì báo lỗi và thử lại.
                    // Pessimistic: khóa dòng ngay từ đầu, người sau phải đợi.
                    r.ConcurrencyMode = ConcurrencyMode.Optimistic;

                    // Dùng chung ApplicationDbContext đã có, không tạo context riêng cho saga.
                    // Nhờ vậy saga và dữ liệu nghiệp vụ nằm trong cùng một transaction, khớp với cơ chế outbox đã bàn.
                    r.ExistingDbContext<ApplicationDbContext>();

                    //Báo cho MassTransit dùng cú pháp và cơ chế khóa của PostgreSQL.
                    r.UsePostgres();
                });
        });

        return services;
    }
}