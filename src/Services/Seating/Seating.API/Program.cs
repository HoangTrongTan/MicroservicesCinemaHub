using BuildingBlocks.Messaging.MassTransit;

var builder = WebApplication.CreateBuilder(args);

// Redis connect IDistributedCache, IConnectMultiplexer
var redisConnectionString = builder.Configuration.GetConnectionString("Redis");
var multiplexer = ConnectionMultiplexer.Connect(redisConnectionString!);

var assembly = typeof(Program).Assembly;
builder.Services.ConfigureHttpJsonOptions(options =>
{
    options.SerializerOptions.Converters.Add(new JsonStringEnumConverter());
});

builder.Services.AddCarter();
builder.Services.AddMediatR(config =>
{
    config.RegisterServicesFromAssemblies(assembly);
    config.AddOpenBehavior(typeof(ValidationBehavior<,>));
    config.AddOpenBehavior(typeof(LoggingBehavior<,>));
});

// Data Service
builder.Services.AddMarten(opts =>
{
    opts.Connection(builder.Configuration.GetConnectionString("Database")!);
    opts.DatabaseSchemaName = "seating";
}).UseLightweightSessions();

builder.Services.AddValidatorsFromAssembly(assembly);

// Cross cutting service
builder.Services.AddExceptionHandler<CustomExceptionHandler>();

// Đăng ký cho RedisSeatLockService(Lua script)
builder.Services.AddSingleton<IConnectionMultiplexer>(multiplexer);
builder.Services.AddSingleton<RedisSeatLockService>();

// Add services to the container
builder.Services.AddStackExchangeRedisCache(options =>
{
    options.ConnectionMultiplexerFactory = () => Task.FromResult<IConnectionMultiplexer>(multiplexer);
});

builder.Services.AddHttpClient<IMovieApiClient, MovieApiClient>(client =>
{
    client.BaseAddress = new Uri(builder.Configuration["ApiSettings:MoviesUrl"]!);
})
.AddStandardResilienceHandler();
// tự động thêm 5 lớp bảo vệ cho client
// Rate Limiter  chặn nếu gửi quá nhiều request
// Total Timeout  timeout toàn bộ flow (default 30s) 
// Retry  tự retry 3 lần nếu lỗi tạm thời 
// Circuit Breaker ngắt mạch nếu API chết liên tục
// Attempt Timeout timeout từng lần retry (default 10s)

builder.Services.AddMessageBroker(builder.Configuration);

builder.Services.AddHealthChecks()
    .AddNpgSql(builder.Configuration.GetConnectionString("Database")!)
    .AddRedis(_ => multiplexer);

var app = builder.Build();
// Configure the HTTP request pipeline
app.MapCarter();
app.UseExceptionHandler(options => { });
app.UseHealthChecks("/health", new HealthCheckOptions
{
    ResponseWriter = UIResponseWriter.WriteHealthCheckUIResponse,
});

app.Run();
