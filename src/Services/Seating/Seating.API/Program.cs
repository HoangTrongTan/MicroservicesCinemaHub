// Config (Fail-Fast) $\rightarrow$ Application $\rightarrow$ Data/Cache $\rightarrow$ Outbound Clients $\rightarrow$ Cross-cutting $\rightarrow$ Middleware Pipeline
using Seating.API.Hubs;

var builder = WebApplication.CreateBuilder(args);

// 1. Validate config ngay lúc boot (Fail-Fast)
var dbConnectionString = builder.Configuration.GetConnectionString("Database")
    ?? throw new InvalidOperationException("Missing ConnectionStrings:Database");
var redisConnectionString = builder.Configuration.GetConnectionString("Redis")
    ?? throw new InvalidOperationException("Missing ConnectionStrings:Redis");
var moviesUrl = builder.Configuration["ApiSettings:MoviesUrl"]
    ?? throw new InvalidOperationException("Missing ApiSettings:MoviesUrl");
var pricingUrl = builder.Configuration["ApiSettings:PricingUrl"]
    ?? throw new InvalidOperationException("Missing ApiSettings:PricingUrl");

var assembly = typeof(Program).Assembly;

builder.Services.AddCinemaHubAuth(builder.Configuration);

builder.Services.ConfigureHttpJsonOptions(options =>
{
    options.SerializerOptions.Converters.Add(new JsonStringEnumConverter());
});

// 2. Application & CQRS (Logging ngoài cùng -> Validation bên trong)
builder.Services.AddCarter();
builder.Services.AddMediatR(config =>
{
    config.RegisterServicesFromAssemblies(assembly);
    config.AddOpenBehavior(typeof(LoggingBehavior<,>));
    config.AddOpenBehavior(typeof(ValidationBehavior<,>));
});
builder.Services.AddValidatorsFromAssembly(assembly);

// 3. Data & Redis (DI tự quản lý Dispose + chống sập khi Redis boot chậm)
builder.Services.AddMarten(opts =>
{
    opts.Connection(dbConnectionString);
    opts.DatabaseSchemaName = "seating";
}).UseLightweightSessions();

builder.Services.AddSingleton<IConnectionMultiplexer>(_ =>
{
    var options = ConfigurationOptions.Parse(redisConnectionString);
    options.AbortOnConnectFail = false;
    return ConnectionMultiplexer.Connect(options);
});

builder.Services.AddStackExchangeRedisCache(options =>
{
    options.InstanceName = "SeatingApi_";
});

//là kỹ thuật bơm service từ DI vào trong Options: nó bảo .NET
//"Ê, lúc khởi tạo RedisCache thì lôi đúng cái IConnectionMultiplexer
//đã đăng ký ở trên ra mà xài chung, đừng mở kết nối mới!".
builder.Services.AddOptions<RedisCacheOptions>()
    .Configure<IConnectionMultiplexer>((options, mux) =>
    {
        options.ConnectionMultiplexerFactory = () => Task.FromResult(mux);
    });

builder.Services.AddSingleton<RedisSeatLockService>();

builder.Services.AddScoped<IPricingGrpcClient, PricingGrpcClient>();

// 4. Outbound Clients (REST dùng Standard, gRPC dùng Custom ResilienceHandler)
builder.Services.AddHttpClient<IMovieApiClient, MovieApiClient>(client =>
{
    client.BaseAddress = new Uri(moviesUrl);
})
.AddStandardResilienceHandler();
// tự động thêm 5 lớp bảo vệ cho client
// Rate Limiter  chặn nếu gửi quá nhiều request
// Total Timeout  timeout toàn bộ flow (default 30s) 
// Retry  tự retry 3 lần nếu lỗi tạm thời 
// Circuit Breaker ngắt mạch nếu API chết liên tục
// Attempt Timeout timeout từng lần retry (default 10s)

builder.Services.AddGrpcClient<PricingProtoService.PricingProtoServiceClient>(o =>
{
    o.Address = new Uri(pricingUrl);
}).AddResilienceHandler("pricing-grpc", pipeline =>
{
    // Retry -> Circuit Breaker -> Timeout
    pipeline.AddRetry(new HttpRetryStrategyOptions
    {
        MaxRetryAttempts = 2, // thử lại tối đa 2 lần
        Delay = TimeSpan.FromMilliseconds(200), //Exponential làm thời gian chờ giãn ra
        BackoffType = DelayBackoffType.Exponential,
        UseJitter = true //cộng thêm vài chục ms ngẫu nhiên để chống hiệu ứng Thundering Herd
                         //(1.000 user cùng lỗi rồi cùng retry đúng 1 tích tắc làm sập luôn server vừa hồi sức).
    });

    pipeline.AddCircuitBreaker(new HttpCircuitBreakerStrategyOptions
    {
        // Trong cửa sổ 30 giây, nếu có ít nhất 5 request đi qua và từ 50% trở lên bị lỗi $\rightarrow$
        // sập cầu dao trong 15 giây. Mọi request trong 15s đó văng ngay BrokenCircuitException trong 0.1ms
        // để rơi vào nhánh Fallback giá gốc, không bắt user đứng chờ vô ích.
        FailureRatio = 0.5,
        SamplingDuration = TimeSpan.FromSeconds(30),
        MinimumThroughput = 5,
        BreakDuration = TimeSpan.FromSeconds(15)
    });
    //Mỗi lần thử tối đa 3 giây. Quá 3 giây mà Pricing.Grpc chưa trả lời thì cắt ngang luôn để giải phóng luồng xử lý (Thread Pool).
    pipeline.AddTimeout(TimeSpan.FromSeconds(Debugger.IsAttached ? 120 : 3));
});

// 5. Messaging, Exception & HealthChecks
builder.Services.AddMessageBroker(builder.Configuration, assembly);
builder.Services.AddExceptionHandler<CustomExceptionHandler>();

builder.Services.AddSignalR()
    //nếu payload đẩy qua SignalR có enum (SeatStatus.Held, Booked, Available)
    //thì JS trên trình duyệt nhận được chuỗi "Held" / "Booked" dễ đọc thay vì số 1 / 2
    .AddJsonProtocol(opts =>
    {
        opts.PayloadSerializerOptions.Converters.Add(new JsonStringEnumConverter());
    })
    //Thêm backplane dùng Redis.
    //Vấn đề cần giải quyết: nếu chạy 3 instance API, client A kết nối instance 1, còn sự kiện xảy ra ở instance 2,
    //thì instance 2 không biết gửi cho client A. Redis làm kênh trung gian: instance nào nhận sự kiện thì publish lên Redis,
    //mọi instance khác nhận và đẩy đến client của mình.
    .AddStackExchangeRedis(redisConnectionString, options =>
    {
        //Prefix 
        //Đặt tiền tố cho các channel pub/sub SignalR dùng trên Redis
        //pub/sub(kênh phát tin) mà SignalR dùng để trao đổi message giữa các instance
        options.Configuration.ChannelPrefix = RedisChannel.Literal("CinemaHub.SignalR");
    });

builder.Services.AddCors(options =>
{
    options.AddPolicy("SignalRDev", policy => policy
        //cho mọi origin được gọi
        .SetIsOriginAllowed(_ => true)
        .AllowAnyHeader()
        .AllowAnyMethod()
        //cho phép gửi cookie, header xác thực. SignalR cần vì client gửi token/credentials.
        .AllowCredentials());
});

builder.Services.AddProblemDetails();

builder.Services.AddHealthChecks()
    .AddNpgSql(dbConnectionString)
    .AddRedis(sp => sp.GetRequiredService<IConnectionMultiplexer>());

var app = builder.Build();

// Configure the HTTP request pipeline
// 6. Middleware Pipeline (ExceptionHandler luôn nằm trên cùng!)
app.UseExceptionHandler(options => { });

//Bật policy CORS
app.UseCors("SignalRDev");

app.UseAuthentication();
app.UseAuthorization();

//Đăng ký hub SignalR tại đường dẫn /hubs/seatmap. Client kết nối tới wss://.../hubs/seatmap.
app.MapHub<SeatMapHub>("/hubs/seatmap");

app.MapCarter();
app.UseHealthChecks("/health", new HealthCheckOptions
{
    ResponseWriter = UIResponseWriter.WriteHealthCheckUIResponse,
});

app.Run();
