using Seating.API.Services;

var builder = WebApplication.CreateBuilder(args);
var redisConnectionString = builder.Configuration.GetConnectionString("Redis");
var multiplexer = ConnectionMultiplexer.Connect(redisConnectionString!);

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

var app = builder.Build();
// Configure the HTTP request pipeline

app.Run();
