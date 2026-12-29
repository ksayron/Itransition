using Npgsql;

namespace Task5.Features.Auth;

public static class Register
{
    public record Request([Required, MaxLength(100)] string Name, [Required, EmailAddress, MaxLength(256)] string Email,
        [Required(AllowEmptyStrings = true), MinLength(1)] string Password);

    public static void Map(RouteGroupBuilder auth) =>
        auth.MapPost("/register", Endpoint).RequireRateLimiting("mail");

    private static async Task<IResult> Endpoint(Request request, UserManager<ApplicationUser> users, AppDb db)
    {
        var error = await Handle(request, users, db);
        return error switch
        {
            null => Results.Json(new { registered = true }, statusCode: 201),
            "duplicate" => Results.Conflict(new { error }),
            _ => Results.BadRequest(new { error })
        };
    }

    internal static async Task<string?> Handle(Request request, UserManager<ApplicationUser> users, AppDb db)
    {
        var email = request.Email.Trim();
        var user = new ApplicationUser { Id = Guid.NewGuid(), Name = request.Name.Trim(), Email = email, UserName = email };
        await using var tx = await db.Database.BeginTransactionAsync();
        try
        {
            var result = await users.CreateAsync(user, request.Password);
            if (!result.Succeeded)
                return result.Errors.Any(e => e.Code is "DuplicateEmail" or "DuplicateUserName") ? "duplicate" : "invalid";
            db.EmailOutbox.Add(new() { UserId = user.Id, Kind = MailKind.Confirmation });
            await db.SaveChangesAsync();
            await tx.CommitAsync();
            return null;
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException
            { SqlState: PostgresErrorCodes.UniqueViolation, ConstraintName: "EmailIndex" or "UserNameIndex" })
        {
            return "duplicate";
        }
    }
}
