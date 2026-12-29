using Microsoft.AspNetCore.DataProtection.EntityFrameworkCore;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;

namespace Task5.Data;

public sealed class ApplicationUser : IdentityUser<Guid>
{
    public string Name { get; set; } = "";
    public DateTime? LastLoginAt { get; set; }
}

public sealed class Activity
{
    public Guid UserId { get; set; }
    public DateTime IntervalStart { get; set; }
    public int Count { get; set; }
}

public enum MailKind { Confirmation, Reset }

public sealed class OutboxMessage
{
    public long Id { get; set; }
    public Guid UserId { get; set; }
    public ApplicationUser User { get; set; } = null!;
    public MailKind Kind { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime NextAttemptAt { get; set; } = DateTime.UtcNow;
    public int Attempts { get; set; }
    public DateTime? SentAt { get; set; }
    public DateTime? CancelledAt { get; set; }
    public string? SecurityStamp { get; set; }
}

public sealed class AppDb(DbContextOptions<AppDb> options)
    : IdentityUserContext<ApplicationUser, Guid>(options), IDataProtectionKeyContext
{
    public DbSet<Activity> Activities => Set<Activity>();
    public DbSet<OutboxMessage> EmailOutbox => Set<OutboxMessage>();
    public DbSet<DataProtectionKey> DataProtectionKeys => Set<DataProtectionKey>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);
        var user = builder.Entity<ApplicationUser>();
        user.Property(u => u.Email).IsRequired();
        user.Property(u => u.NormalizedEmail).IsRequired();
        user.HasIndex(u => u.NormalizedEmail).IsUnique();
        user.Property(u => u.Name).HasMaxLength(100);

        var activity = builder.Entity<Activity>();
        activity.HasKey(a => new { a.UserId, a.IntervalStart });
        activity.HasIndex(a => a.IntervalStart);
        activity.HasOne<ApplicationUser>().WithMany().HasForeignKey(a => a.UserId).OnDelete(DeleteBehavior.Cascade);

        var mail = builder.Entity<OutboxMessage>();
        mail.Property(m => m.Kind).HasConversion<string>();
        mail.HasOne(m => m.User).WithMany().HasForeignKey(m => m.UserId).OnDelete(DeleteBehavior.Cascade);
        mail.HasIndex(m => m.NextAttemptAt).HasFilter("\"SentAt\" IS NULL AND \"CancelledAt\" IS NULL");
    }
}
