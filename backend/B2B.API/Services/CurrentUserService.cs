using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using B2B.Application.Interfaces;
using B2B.Domain.Constants;

namespace B2B.API.Services;

public sealed class CurrentUserService(IHttpContextAccessor httpContextAccessor) : ICurrentUserService
{
    private ClaimsPrincipal? Principal => httpContextAccessor.HttpContext?.User;

    public bool IsAuthenticated => Principal?.Identity?.IsAuthenticated ?? false;

    public Guid? UserId
    {
        get
        {
            string? raw = Principal?.FindFirstValue(JwtRegisteredClaimNames.Sub)
                ?? Principal?.FindFirstValue(ClaimTypes.NameIdentifier);
            return Guid.TryParse(raw, out Guid id) ? id : null;
        }
    }

    public string? Email =>
        Principal?.FindFirstValue(JwtRegisteredClaimNames.Email)
        ?? Principal?.FindFirstValue(ClaimTypes.Email);

    public string? Role =>
        Principal?.FindFirstValue("role")
        ?? Principal?.FindFirstValue(ClaimTypes.Role);

    public Guid? DealerId
    {
        get
        {
            string? raw = Principal?.FindFirstValue("dealer_id");
            return Guid.TryParse(raw, out Guid id) ? id : null;
        }
    }

    public bool IsAdmin =>
        IsAuthenticated && string.Equals(Role, RoleNames.Admin, StringComparison.OrdinalIgnoreCase);

    public bool IsDealer =>
        IsAuthenticated &&
        string.Equals(Role, RoleNames.Dealer, StringComparison.OrdinalIgnoreCase) &&
        DealerId.HasValue;
}
