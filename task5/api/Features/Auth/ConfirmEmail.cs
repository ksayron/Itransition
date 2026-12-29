using Microsoft.AspNetCore.WebUtilities;
using System.Text;

namespace Task5.Features.Auth;

public static class ConfirmEmail
{
    public record Request(Guid UserId, [Required] string Code);
    public static void Map(RouteGroupBuilder auth) => auth.MapPost("/confirm-email", Endpoint);

    private static async Task<IResult> Endpoint(Request input, UserManager<ApplicationUser> users) =>
        await Handle(input, users) ? Results.Ok() : Results.BadRequest(new { error = "invalidLink" });

    internal static async Task<bool> Handle(Request input, UserManager<ApplicationUser> users)
    {
        var user = await users.FindByIdAsync(input.UserId.ToString());
        return user != null && (await users.ConfirmEmailAsync(user, EmailCode.Decode(input.Code))).Succeeded;
    }
}

internal static class EmailCode
{
    internal static string Decode(string code)
    {
        try { return Encoding.UTF8.GetString(WebEncoders.Base64UrlDecode(code)); }
        catch (FormatException) { return ""; }
    }
}
