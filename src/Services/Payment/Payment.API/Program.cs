using BuildingBlocks.Security;

var builder = WebApplication.CreateBuilder(args);
var assembly = Assembly.GetExecutingAssembly();
var connectionStr = builder.Configuration.GetConnectionString("Database")
    ?? throw new InvalidOperationException("Thiếu cấu hình ConnectionString:Database!");

builder.Services.AddCinemaHubAuth(builder.Configuration);

builder.Services.AddCarter();
builder.Services.AddMediatR(cfg =>
{
    cfg.RegisterServicesFromAssembly(assembly);
    cfg.AddOpenBehavior(typeof(LoggingBehavior<,>));
    cfg.AddOpenBehavior(typeof(ValidationBehavior<,>));
});
builder.Services.AddValidatorsFromAssembly(assembly);
builder.Services.AddSingleton(TimeProvider.System);

builder.Services.AddDbContext<PaymentDbContext>(options =>
    options.UseNpgsql(connectionStr));

// Rabbit Mq
builder.Services.AddMessageBroker(builder.Configuration, assembly, bus =>
{
    bus.AddEntityFrameworkOutbox<PaymentDbContext>(o =>
    {
        o.UsePostgres();
        o.QueryDelay = TimeSpan.FromSeconds(1);
        o.UseBusOutbox();
    });

    bus.AddConfigureEndpointsCallback((context, _, cfg) =>
    {
        cfg.UseEntityFrameworkOutbox<PaymentDbContext>(context);
    });
});

builder.Services.AddExceptionHandler<CustomExceptionHandler>();
builder.Services.AddProblemDetails();

builder.Services.AddHealthChecks()
    .AddNpgSql(connectionStr);

var app = builder.Build();

app.UseExceptionHandler(opts => { });

app.UseAuthentication();
app.UseAuthorization();

app.MapCarter();
app.UseHealthChecks("/health", new HealthCheckOptions
{
    ResponseWriter = UIResponseWriter.WriteHealthCheckUIResponse
});

app.Run();
