namespace Task5.Features.Users;

public record Selection([Required, MinLength(1)] Guid[] Ids);
public record CommandResult(int AffectedCount, bool SignedOut);

public sealed class UserCommands(AppDb db, ActivityService activity)
{
    public async Task<CommandResult> Apply(Guid actor, Guid[] ids, Func<IQueryable<ApplicationUser>, Task<int>> change)
    {
        await using var tx = await db.Database.BeginTransactionAsync();
        var count = await change(db.Users.Where(u => ids.Contains(u.Id)));
        var signedOut = ids.Contains(actor) && !await db.Users.AnyAsync(u =>
            u.Id == actor && (!u.LockoutEnabled || u.LockoutEnd == null || u.LockoutEnd < DateTimeOffset.UtcNow));
        if (count > 0) await activity.Record(actor);
        await tx.CommitAsync();
        return new(count, signedOut);
    }
}
