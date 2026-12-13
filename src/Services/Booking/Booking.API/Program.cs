var builder = WebApplication.CreateBuilder(args);

builder.Services
    .AddApplicationServices(builder.Configuration)
    .AddInfrastructureServices(builder.Configuration)
    .AddApiServices(builder.Configuration);

//Cho phép framework khám phá các endpoint (Minimal API như MapPost, MapGet) và lấy thông tin route, parameter, response.
builder.Services.AddEndpointsApiExplorer();

var app = builder.Build();

app.UseApiServices();

app.Run();
