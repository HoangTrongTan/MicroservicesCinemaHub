using System.Security.Claims;

namespace BuildingBlocks.Security;

public class CurrentUser 
    (IHttpContextAccessor httpContextAccessor)
    : ICurrentUser
{
    private ClaimsPrincipal? User => httpContextAccessor.HttpContext?.User;
    public bool IsAuthenticated => User?.Identity?.IsAuthenticated ?? false;
    public Guid UserId
    {
        get
        {
            //n OIDC/ JWT của Keycloak, mỗi user(admin1, customer1,
            //staff1) được cấp 1 UUID(Guid) duy nhất nằm ở trường "sub" bên trong token.
            //FindFirstValue duyệt danh sách các cặp Key-Value (Claims) bên trong ClaimsPrincipal
            var sub = User?.FindFirstValue(ClaimTypes.NameIdentifier)
                ?? User?.FindFirstValue("sub");

            return Guid.TryParse(sub, out var id)
                ? id
                : throw new UnauthorizedAccessException("Token thiếu hoặc sai định dạng claim 'sub'!");
        }
    }

    public string? Email => User?.FindFirstValue(ClaimTypes.Email) ?? User?.FindFirstValue("email");

    public bool IsInRole(string role) => User?.IsInRole(role) ?? false;
}