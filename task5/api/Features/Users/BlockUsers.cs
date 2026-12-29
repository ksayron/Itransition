namespace Task5.Features.Users;

public static class BlockUsers
{
    public static void Map(RouteGroupBuilder group) => group.MapPost("/block", Endpoint);

    private static async Task<IResult> Endpoint(Selection selection, ClaimsPrincipal principal, UserCommands commands) =>
        Results.Ok(await commands.Apply(Sessions.UserId(principal), selection.Ids, Handle));

    internal static Task<int> Handle(IQueryable<ApplicationUser> users) =>
        users.Where(u => !u.LockoutEnabled || u.LockoutEnd == null || u.LockoutEnd < DateTimeOffset.UtcNow)
            .ExecuteUpdateAsync(set => set
                .SetProperty(u => u.LockoutEnabled, true)
                .SetProperty(u => u.LockoutEnd, DateTimeOffset.UtcNow.AddYears(1000))
                .SetProperty(u => u.ConcurrencyStamp, u => Guid.NewGuid().ToString()));
}
