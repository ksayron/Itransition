using Microsoft.EntityFrameworkCore;
using System.Security.Cryptography;
using System.Text;
using YDotNet.Server.EntityFramework;

class Database : DbContext
{
    public Database(DbContextOptions<Database> options) : base(options)
    {
    }

    public DbSet<Board> Boards => Set<Board>();
    public DbSet<Guest> Guests => Set<Guest>();
    public DbSet<Page> Pages => Set<Page>();
    public DbSet<Thumbnail> Thumbnails => Set<Thumbnail>();
    public DbSet<Activity> Activities => Set<Activity>();
    public DbSet<Member> Members => Set<Member>();

    protected override void OnModelCreating(ModelBuilder b)
    {
        b.UseYDotNet();

        b.Entity<Guest>().HasIndex(g => g.Session).IsUnique();
        b.Entity<Member>().HasKey(m => new { m.BoardId, m.GuestId });

        b.Entity<Thumbnail>().HasOne<Page>().WithOne()
            .HasForeignKey<Thumbnail>(t => t.Id)
            .OnDelete(DeleteBehavior.Cascade);

        b.Entity<Activity>().HasIndex(a => new { a.BoardId, a.Id });
    }
    public Task<Guest?> Current(HttpContext http)
    {
        if (!http.Request.Cookies.TryGetValue("task7", out var value))
            return Task.FromResult<Guest?>(null);

        var hash = Hash(value);

        return Guests.SingleOrDefaultAsync(g => g.Session == hash);
    }

    public static string Token() => Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
    public static string Hash(string value) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(value)));
    public void Log(Board board, Guest actor, string title, Page? page = null, string? element = null)
    {
        board.Updated = DateTime.UtcNow;

        Activities.Add(new Activity
        {
            BoardId = board.Id, Guest = actor,
            Title = title, Element = element,
            PageId = page?.Id, PageName = page?.Name
        });
    }
}
