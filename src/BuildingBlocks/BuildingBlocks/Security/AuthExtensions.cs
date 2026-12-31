namespace BuildingBlocks.Security;

public static class AuthExtensions
{
    public static class Policies
    {
        public const string AdminOnly = "AdminOnly";
        public const string CustomerOnly = "CustomerOnly";
        public const string StaffOnly = "StaffOnly";
    }

    public static IServiceCollection AddCinemaHubAuth(
        this IServiceCollection services, IConfiguration configuration)
    {
        var authority = configuration["Auth:Authority"]
            ?? throw new InvalidOperationException("Thiếu cấu hình Auth:Authority (Keycloak Realm URL)!");
        //nếu key không tồn tại thì dùng giá trị mặc định true
        var requireHttps = configuration.GetValue("Auth:RequireHttpsMetadata", true);

        services.AddHttpContextAccessor();
        services.AddScoped<ICurrentUser, CurrentUser>();
        services.AddTransient<IClaimsTransformation, KeycloakRoleClaimsTransformation>();

        services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
            .AddJwtBearer(options =>
            {
                options.Authority = authority; // VD: http://192.168.17.131:8180/realms/cinemahub
                options.RequireHttpsMetadata = requireHttps; // Dev=false, Production BẮT BUỘC true!
                //MapInboundClaims là đổi tên từ JWT chuẩn claim sang chuẩn của .NET
                options.MapInboundClaims = false; // Giữ nguyên tên claim 'sub' chuẩn OIDC!

                options.TokenValidationParameters = new TokenValidationParameters
                {
                    //aud (audience) là token này dành cho ai.
                    ValidateAudience = false, // Keycloak public client mặc định aud="account"; lên Prod thì bật true + cấu hình Audience Mapper!
                    ValidateIssuer = true, //Kiểm tra iss (issuer) của token phải khớp với Authority đã cấu hình
                    ValidateLifetime = true, //Kiểm tra token còn hạn (exp) và đã có hiệu lực (nbf).
                    //Nếu không có, token vừa hết hạn 1 giây có thể bị từ chối do lệch đồng hồ nhỏ.
                    ClockSkew = TimeSpan.FromSeconds(30), //Cho phép lệch giờ 30 giây giữa server xác thực và server API.
                    RoleClaimType = ClaimTypes.Role, //Chỉ định claim nào là role để [Authorize(Roles = "...")] và User.IsInRole(...) đọc
                };

                //Khi dùng WebSocket trong trình duyệt,
                //API WebSocket của JavaScript không cho đặt header Authorization khi mở kết nối.
                //Vì vậy client SignalR gửi token theo dạng:
                //Bắt buộc cho SignalWebsocket: trình duyệt gửi token qua ?access_token=... thay vì Header!
                options.Events = new JwtBearerEvents
                {
                    //Sự kiện chạy trước khi JwtBearer xác thực token, cho phép bạn chỉnh token sẽ được kiểm tra.
                    OnMessageReceived = context =>
                    {
                        var accessToken = context.Request.Query["access_token"];
                        var path = context.HttpContext.Request.Path;

                        if (!string.IsNullOrEmpty(accessToken) && path.StartsWithSegments("/hubs"))
                        {
                            context.Token = accessToken;
                        }

                        return Task.CompletedTask;
                    }
                };
            });
        //AddAuthorizationBuilder() để gắn vào endpoint hoặc controller
        //app.MapGet("/admin/report", () => ...)
        //.RequireAuthorization(Policies.AdminOnly);
        //[Authorize(Policy = Policies.CustomerOnly)]
        //public class BookingController : ControllerBase { }
        services.AddAuthorizationBuilder()
            .AddPolicy(Policies.AdminOnly, p => p.RequireRole("Admin"))
            .AddPolicy(Policies.CustomerOnly, p => p.RequireRole("Customer", "Admin"))
            .AddPolicy(Policies.StaffOnly, p => p.RequireRole("Staff", "Admin"));

        return services;
    }
}