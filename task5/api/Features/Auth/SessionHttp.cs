namespace Task5.Features.Auth;

internal static class SessionHttp
{
    public const string Cookie = "directory.refresh";

    public static CookieOptions Settings(HttpContext ctx) => new()
    {
        HttpOnly = true, Secure = ctx.Request.IsHttps || !ctx.RequestServices.GetRequiredService<IHostEnvironment>().IsDevelopment(),
        SameSite = SameSiteMode.Strict, Path = "/api/auth"
    };

    public static IResult Respond(HttpContext ctx, SessionResult result)
    {
        if (result.Tokens is not { } tokens)
        {
            ctx.Response.Cookies.Delete(Cookie, Settings(ctx));
            return Results.Json(new { result.Error }, statusCode: result.Error is "blocked" or "deleted" ? 403 : 401);
        }
        var settings = Settings(ctx);
        settings.Expires = tokens.RefreshExpires;
        ctx.Response.Cookies.Append(Cookie, tokens.RefreshToken, settings);
        return Results.Ok(new { tokens.AccessToken, tokens.UserId });
    }
}
