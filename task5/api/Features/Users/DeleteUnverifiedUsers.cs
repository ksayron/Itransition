namespace Task5.Features.Users;

public static class DeleteUnverifiedUsers
{
    public static void Map(RouteGroupBuilder group) => group.MapPost("/delete-unverified", Endpoint);

    private static async Task<IResult> Endpoint(Selection selection, ClaimsPrincipal principal, UserCommands commands) =>
        Results.Ok(await commands.Apply(Sessions.UserId(principal), selection.Ids, Handle));

    internal static Task<int> Handle(IQueryable<ApplicationUser> users) =>
        users.Where(u => !u.EmailConfirmed).ExecuteDeleteAsync();
}
