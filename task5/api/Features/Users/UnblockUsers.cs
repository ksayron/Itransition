namespace Task5.Features.Users;

public static class UnblockUsers
{
    public static void Map(RouteGroupBuilder group) => group.MapPost("/unblock", Endpoint);

    private static async Task<IResult> Endpoint(Selection selection, ClaimsPrincipal principal, UserCommands commands) =>
        Results.Ok(await commands.Apply(Sessions.UserId(principal), selection.Ids, Handle));

    internal static Task<int> Handle(IQueryable<ApplicationUser> users) =>
        users.Where(u => u.LockoutEnabled && u.LockoutEnd >= DateTimeOffset.UtcNow)
            .ExecuteUpdateAsync(set => set
                .SetProperty(u => u.LockoutEnd, (DateTimeOffset?)null)
                .SetProperty(u => u.ConcurrencyStamp, u => Guid.NewGuid().ToString()));
}
