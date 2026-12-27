using BuildingBlocks.Security;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddCinemaHubAuth(builder.Configuration);

// Add services to the container.
//1. DbContext (PostgresSQL)
builder.Services.AddDbContext<PricingDbContext>(options =>
{
    options.UseNpgsql(builder.Configuration.GetConnectionString("Database")!, npgsql =>
    {
        // config cho ef migrate chui vào schema pricing
        npgsql.MigrationsHistoryTable("__EFMigrationsHistory", "pricing");
    });
});

// 2. gRPC + Exception Interceptor + Reflection 
// AddGrpcReflection để postman đỡ phải import tay
builder.Services.AddGrpc(options =>
{
    options.Interceptors.Add<GrpcExceptionInterceptor>();
});
builder.Services.AddGrpcReflection();

builder.Services.AddGrpcHealthChecks()
    .AddCheck("PricingService", () => HealthCheckResult.Healthy())
    .AddNpgSql(builder.Configuration.GetConnectionString("Database")!);

builder.Services.AddMessageBroker(builder.Configuration, typeof(Program).Assembly, bus =>
{
    bus.AddConfigureEndpointsCallback((_, _, cfg) =>
    {
        cfg.UseMessageRetry(r => r.Intervals(100, 300, 500, 1000));
    });
});

var app = builder.Build();

app.UseAuthentication();
app.UseAuthorization();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    await app.InitialiseDatabaseAsync();
}

// Map endpoint gRPC
app.MapGrpcService<PricingService>();
app.MapGrpcHealthChecksService();

// Để postman tự động soi danh sách RPC kh cần import tay.
app.MapGrpcReflectionService();

app.MapHealthChecks("/health", new HealthCheckOptions
{
    ResponseWriter = UIResponseWriter.WriteHealthCheckUIResponse
});

app.Run();

// Add-Migration InitailCreate -OutputDir Migrations