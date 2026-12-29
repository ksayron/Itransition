namespace Task5.Features.Auth;

public static class ResetPassword
{
    public record Request(Guid UserId, [Required] string Code, [Required(AllowEmptyStrings = true), MinLength(1)] string Password);
    public static void Map(RouteGroupBuilder auth) => auth.MapPost("/reset-password", Endpoint);

    private static async Task<IResult> Endpoint(Request input, UserManager<ApplicationUser> users) =>
        await Handle(input, users) ? Results.Ok() : Results.BadRequest(new { error = "invalidLink" });

    internal static async Task<bool> Handle(Request input, UserManager<ApplicationUser> users)
    {
        var user = await users.FindByIdAsync(input.UserId.ToString());
        return user is { EmailConfirmed: true } &&
            (await users.ResetPasswordAsync(user, EmailCode.Decode(input.Code), input.Password)).Succeeded;
    }
}
