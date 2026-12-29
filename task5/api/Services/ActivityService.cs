namespace Task5.Services;

public sealed class ActivityService(AppDb db)
{
    public const int Buckets = 12;
    public static readonly TimeSpan Width = TimeSpan.FromMinutes(5);

    public static DateTime Bucket(DateTime utc) => utc.AddTicks(-(utc.Ticks % Width.Ticks));

    public Task Record(Guid userId)
    {
        var start = Bucket(DateTime.UtcNow);
        return db.Database.ExecuteSqlInterpolatedAsync($"""
            INSERT INTO "Activities" ("UserId", "IntervalStart", "Count")
            SELECT "Id", {start}, 1 FROM "AspNetUsers" WHERE "Id" = {userId}
            ON CONFLICT ("UserId", "IntervalStart")
            DO UPDATE SET "Count" = "Activities"."Count" + 1
            """);
    }
}
