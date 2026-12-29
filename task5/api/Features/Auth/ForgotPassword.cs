namespace Task5.Features.Auth;

public static class ForgotPassword
{
    public record Request([Required, EmailAddress, MaxLength(256)] string Email);
    public static void Map(RouteGroupBuilder auth) =>
        auth.MapPost("/forgot-password", Endpoint).RequireRateLimiting("mail");

    private static async Task<IResult> Endpoint(Request input, UserManager<ApplicationUser> users, AppDb db)
    {
        await Handle(input, users, db);
        return Results.Accepted();
    }

    internal static async Task Handle(Request input, UserManager<ApplicationUser> users, AppDb db)
    {
        var user = await users.FindByEmailAsync(input.Email.Trim());
        if (user is not { EmailConfirmed: true }) return;
        var since = DateTime.UtcNow.AddMinutes(-1);
        if (await db.EmailOutbox.AnyAsync(m => m.UserId == user.Id && m.Kind == MailKind.Reset && m.CreatedAt > since))
            return;
        db.EmailOutbox.Add(new() { UserId = user.Id, Kind = MailKind.Reset, SecurityStamp = user.SecurityStamp });
        await db.SaveChangesAsync();
    }
}
