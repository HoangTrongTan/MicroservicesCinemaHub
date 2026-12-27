using Microsoft.AspNetCore.Authentication;
using System.Security.Claims;

namespace BuildingBlocks.Security;

//IClaimsTransformation nó bổ sung hoặc chuyển đổi claim (thông tin về người dùng) sau khi người dùng đã xác thực xong,
//thường dùng để lấy role từ token của Keycloak.
public class KeycloakRoleClaimsTransformation : IClaimsTransformation
{
    public Task<ClaimsPrincipal> TransformAsync(ClaimsPrincipal principal)
    {
        if (principal.Identity is not ClaimsIdentity identity || !identity.IsAuthenticated)
            return Task.FromResult(principal);

        var realmAccessClaim = identity.FindFirst("realm_access");
        if (realmAccessClaim is null || string.IsNullOrWhiteSpace(realmAccessClaim.Value))
            return Task.FromResult(principal);

        using var doc = JsonDocument.Parse(realmAccessClaim.Value);
        if (doc.RootElement.TryGetProperty("roles", out var rolesElement) &&
            rolesElement.ValueKind == JsonValueKind.Array)
        {
            //EnumerateArray() duyệt từng phần tử trong một mảng JSON
            foreach (var role in rolesElement.EnumerateArray())
            {
                var roleName = role.GetString();
                if (!string.IsNullOrWhiteSpace(roleName) && !identity.HasClaim(ClaimTypes.Role, roleName))
                {
                    identity.AddClaim(new Claim(ClaimTypes.Role, roleName));
                }
            }
        }

        return Task.FromResult(principal);
    }
}