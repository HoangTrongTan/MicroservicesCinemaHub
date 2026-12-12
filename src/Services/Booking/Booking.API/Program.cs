var builder = WebApplication.CreateBuilder(args);
var assembly = typeof(Program).Assembly;

builder.Services.AddMediatR(cfg =>
{
    cfg.RegisterServicesFromAssemblies(assembly);
});
builder.Services.AddInfrastructureServices(builder.Configuration);

var app = builder.Build();

app.Run();
