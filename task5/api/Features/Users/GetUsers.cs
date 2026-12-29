namespace Task5.Features.Users;

public static class GetUsers
{
    public record Row(Guid Id, string Name, string Email, bool EmailConfirmed, bool Blocked, DateTime? LastLoginAt, int[] Activity);
    public record DirectoryResult(DateTime LastBucket, List<Row> Users);

    public static void Map(RouteGroupBuilder group) => group.MapGet("/", Endpoint);

    private static async Task<IResult> Endpoint(AppDb db, CancellationToken cancellation) =>
        Results.Ok(await Handle(db, cancellation));

    internal static async Task<DirectoryResult> Handle(AppDb db, CancellationToken cancellation)
    {
        var now = DateTime.UtcNow;
        var end = ActivityService.Bucket(now);
        var start = end - ActivityService.Width * (ActivityService.Buckets - 1);
        var users = await db.Users.OrderByDescending(u => u.LastLoginAt.HasValue)
            .ThenByDescending(u => u.LastLoginAt).ThenBy(u => u.Id)
            .Select(u => new { u.Id, u.Name, u.Email, u.EmailConfirmed, u.LastLoginAt,
                Blocked = u.LockoutEnabled && u.LockoutEnd >= now })
            .ToListAsync(cancellation);
        var activity = await db.Activities.AsNoTracking().Where(a => a.IntervalStart >= start && a.IntervalStart <= end)
            .ToListAsync(cancellation);
        var byUser = activity.ToLookup(a => a.UserId);

        return new(end, users.Select(u =>
        {
            var counts = new int[ActivityService.Buckets];
            foreach (var item in byUser[u.Id])
                counts[(int)((item.IntervalStart - start) / ActivityService.Width)] = item.Count;
            return new Row(u.Id, u.Name, u.Email!, u.EmailConfirmed, u.Blocked, u.LastLoginAt, counts);
        }).ToList());
    }
}
