namespace Task5.Features.Auth;

public static class RefreshToken
{
    public static void Map(RouteGroupBuilder auth) => auth.MapPost("/refresh", Endpoint);

    private static async Task<IResult> Endpoint(HttpContext context, Sessions sessions, AppDb db)
    {
        if (context.Request.Headers["X-Directory"] != "1") return Results.BadRequest();
        var refresh = context.Request.Cookies[SessionHttp.Cookie];
        return SessionHttp.Respond(context, await Handle(refresh, sessions, db));
    }

    internal static async Task<SessionResult> Handle(string? refresh, Sessions sessions, AppDb db)
    {
        var principal = sessions.ReadRefresh(refresh);
        if (principal is null) return new(Error: "expired");
        var user = await db.Users.FindAsync(Sessions.UserId(principal));
        if (Sessions.Denied(user, principal) is { } error) return new(Error: error);
        return new(await sessions.Issue(user!));
    }
}
