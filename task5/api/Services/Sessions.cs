using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.BearerToken;
using Microsoft.Extensions.Options;

namespace Task5.Services;

public record TokenPair(string AccessToken, string RefreshToken, DateTimeOffset RefreshExpires, Guid UserId);
public record SessionResult(TokenPair? Tokens = null, string? Error = null);

public sealed class Sessions(SignInManager<ApplicationUser> signIn, IOptionsMonitor<BearerTokenOptions> options)
{
    private static readonly string StampClaim = new ClaimsIdentityOptions().SecurityStampClaimType;
    private readonly BearerTokenOptions settings = options.Get(IdentityConstants.BearerScheme);

    public async Task<TokenPair> Issue(ApplicationUser user)
    {
        var principal = await signIn.CreateUserPrincipalAsync(user);
        var now = DateTimeOffset.UtcNow;
        AuthenticationTicket Ticket(TimeSpan lifetime) => new(principal,
            new AuthenticationProperties { IssuedUtc = now, ExpiresUtc = now + lifetime }, IdentityConstants.BearerScheme);

        return new(settings.BearerTokenProtector.Protect(Ticket(settings.BearerTokenExpiration)),
            settings.RefreshTokenProtector.Protect(Ticket(settings.RefreshTokenExpiration)),
            now + settings.RefreshTokenExpiration, user.Id);
    }

    public ClaimsPrincipal? ReadRefresh(string? value)
    {
        var ticket = value is null ? null : settings.RefreshTokenProtector.Unprotect(value);
        return ticket?.Properties.ExpiresUtc > DateTimeOffset.UtcNow ? ticket.Principal : null;
    }

    public static Guid UserId(ClaimsPrincipal principal) =>
        Guid.Parse(principal.FindFirstValue(ClaimTypes.NameIdentifier)!);

    public static bool Blocked(ApplicationUser user) => user.LockoutEnabled && user.LockoutEnd >= DateTimeOffset.UtcNow;

    public static string? Denied(ApplicationUser? user, ClaimsPrincipal principal)
    {
        if (user == null) return "deleted";
        if (Blocked(user)) return "blocked";
        return principal.FindFirstValue(StampClaim) == user.SecurityStamp ? null : "expired";
    }
}
