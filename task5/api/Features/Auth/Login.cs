namespace Task5.Features.Auth;

public static class Login
{
    public record Request([Required, EmailAddress] string Email, [Required(AllowEmptyStrings = true), MinLength(1)] string Password);
    public static void Map(RouteGroupBuilder auth) => auth.MapPost("/login", Endpoint);

    private static async Task<IResult> Endpoint(Request request, HttpContext ctx, UserManager<ApplicationUser> users,
        AppDb db, Sessions sessions, ActivityService activity) =>
        SessionHttp.Respond(ctx, await Handle(request, users, db, sessions, activity));

    internal static async Task<SessionResult> Handle(Request request, UserManager<ApplicationUser> users,
        AppDb db, Sessions sessions, ActivityService activity)
    {
        var user = await users.FindByEmailAsync(request.Email.Trim());
        if (user == null || !await users.CheckPasswordAsync(user, request.Password))
            return new(Error: "credentials");
        if (Sessions.Blocked(user)) return new(Error: "blocked");

        await using var tx = await db.Database.BeginTransactionAsync();
        var changed = await db.Users.Where(u => u.Id == user.Id && u.SecurityStamp == user.SecurityStamp)
            .ExecuteUpdateAsync(s => s.SetProperty(u => u.LastLoginAt, DateTime.UtcNow));
        if (changed != 1) return new(Error: "expired");
        await activity.Record(user.Id);
        await tx.CommitAsync();
        return new(await sessions.Issue(user));
    }
}
