namespace Task5.Features.Auth;

public static class Logout
{
    public static void Map(RouteGroupBuilder auth) => auth.MapPost("/logout", (HttpContext context) =>
    {
        if (context.Request.Headers["X-Directory"] != "1") return Results.BadRequest();
        context.Response.Cookies.Delete(SessionHttp.Cookie, SessionHttp.Settings(context));
        return Results.NoContent();
    });
}
