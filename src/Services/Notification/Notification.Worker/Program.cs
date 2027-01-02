QuestPDF.Settings.License = LicenseType.Community;

var builder = Host.CreateApplicationBuilder(args);

builder.Services.Configure<EmailSettings>(builder.Configuration.GetSection(EmailSettings.SectionName));
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddSingleton<TicketPdfGenerator>();
builder.Services.AddScoped<EmailService>();

//Quatz.NET chạy ngầm + Graceful Shutdown đợi job gửi xong mail mới tắt container
builder.Services.AddQuartz();
builder.Services.AddQuartzHostedService(opt => opt.WaitForJobsToComplete = true);

builder.Services.AddMessageBroker(builder.Configuration, typeof(Program).Assembly, bus =>
{
    //tạo tên queue có prefix riêng tránh masstransit gửi trùng
    bus.SetEndpointNameFormatter(new KebabCaseEndpointNameFormatter("notification", false));
});

var host = builder.Build();
host.Run();