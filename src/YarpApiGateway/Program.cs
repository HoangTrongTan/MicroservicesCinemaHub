using Microsoft.AspNetCore.RateLimiting;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddCinemaHubAuth(builder.Configuration);

builder.Services.AddReverseProxy()
    .LoadFromConfig(builder.Configuration.GetSection("ReverseProxy")!);

//Request đến endpoint có policy "anti-scalping"
// → lấy sub (hoặc IP) → partitionKey
// → đếm trong 1 phút gần nhất của partition đó
// → còn trong 10 → cho qua
// → vượt → 429, không vào handler
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;

    options.AddFixedWindowLimiter("fixed", opt =>
    {
        opt.PermitLimit = 100; //100 req
        opt.Window = TimeSpan.FromMinutes(1);
        opt.QueueLimit = 0;
    });

    options.AddPolicy("anti-scalping", httpContext =>
    {
        // sub do standard JWT claims của KeyCloak sinh ra payload này
        var userId = httpContext.User.FindFirst("sub")?.Value;
        var partitionKey = !string.IsNullOrEmpty(userId)
            ? $"user:{userId}"
            : $"ip:{httpContext.Connection.RemoteIpAddress}"; //Đếm theo ip
        return RateLimitPartition.GetSlidingWindowLimiter(
            partitionKey: partitionKey,
            factory: _ => new SlidingWindowRateLimiterOptions
            {
                PermitLimit = 10, //tối đa 10 request trong một cửa sổ.
                Window = TimeSpan.FromMinutes(1), //cửa sổ dài 1 phút.
                SegmentsPerWindow = 4,//chia cửa sổ thành 4 đoạn 15 giây
                QueueLimit = 0//không xếp hàng chờ. Vượt giới hạn thì trả 429 Too Many Requests ngay.
            });
    });

});

builder.Services.AddCors(options =>
{
    options.AddPolicy("GatewayDev", policy => policy
        .SetIsOriginAllowed(_ => true)
        .AllowAnyHeader()
        .AllowAnyMethod()
        .AllowCredentials()
        //cho phép JavaScript ở trình duyệt đọc được header X-Correlation-Id trong response.
        .WithExposedHeaders("X-Correlation-Id"));
});

var app = builder.Build();

app.UseCors("GatewayDev");

//gắn một mã truy vết (correlation ID) cho mỗi request
app.Use(async (context, next) =>
{
    const string headerName = "X-Correlation-Id";
    var incoming = context.Request.Headers[headerName].FirstOrDefault();
    var correlationId = string.IsNullOrWhiteSpace(incoming)
        ? Guid.NewGuid().ToString("N")//N là kh gạch ngang
        : incoming;

    context.Request.Headers[headerName] = correlationId;
    context.Response.OnStarting(() =>
    {
        context.Response.Headers[headerName] = correlationId;

        return Task.CompletedTask;
    });
    await next();
});

app.UseAuthentication();
app.UseAuthorization();
app.UseRateLimiter();
app.MapReverseProxy();

app.Run();
