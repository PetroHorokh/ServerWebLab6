using System.Security.Claims;
using Microsoft.AspNetCore.Http;

namespace Cinema.ServiceDefaults;

public interface ICurrentUserService
{
    bool IsAuthenticated { get; }

    Guid UserId { get; }

    string? DisplayName { get; }

    bool IsInRole(string role);
}

public class HttpContextCurrentUserService(IHttpContextAccessor httpContextAccessor) : ICurrentUserService
{
    protected virtual ClaimsPrincipal? Principal => httpContextAccessor.HttpContext?.User;

    public bool IsAuthenticated => Principal?.Identity?.IsAuthenticated == true;

    public Guid UserId
    {
        get
        {
            var value = Principal?.FindFirstValue(CinemaClaimTypes.UserId);
            return Guid.TryParse(value, out var userId)
                ? userId
                : throw new InvalidOperationException("There is no signed-in user.");
        }
    }

    public string? DisplayName => Principal?.FindFirstValue(CinemaClaimTypes.DisplayName);

    public bool IsInRole(string role) => Principal?.IsInRole(role) ?? false;
}
