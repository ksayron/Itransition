using Microsoft.EntityFrameworkCore;

static class Boards
{
    static bool Public(Rights? rights)
    {
        return rights == Rights.None ||
            rights == Rights.View ||
            rights == (Rights.View | Rights.Edit) ||
            rights == (Rights.View | Rights.Edit | Rights.Pages);
    }

    static bool Valid(Rights? rights)
    {
        if (rights == null || rights == Rights.None)
            return true;

        var value = (int)rights.Value;

        return value >= (int)Rights.View &&
            value <= (int)Rights.All &&
            rights.Value.HasFlag(Rights.View);
    }
    public static void MapBoards(this WebApplication app)
    {
        app.MapGet("/api/boards", List);
        app.MapPost("/api/boards", Create);
        app.MapGet("/api/preview/{page:guid}", Preview);

        var group = app.MapGroup("/api/boards/{id:guid}");
        group.MapGet("", Details);
        group.MapPost("/{action}", Update);
        group.MapGet("/history", History);
    }

    static async Task<IResult> List(Database db, HttpContext http, Collaboration live)
    {
        var guest = await db.Current(http);
        var id = guest?.Id ?? Guid.Empty;

        var rows = await db.Boards
            .AsNoTracking()
            .Where(b => b.OwnerId == id ||
                (b.Members
                    .Where(m => m.GuestId == id)
                    .Select(m => m.Access)
                    .FirstOrDefault() ?? b.Access) != Rights.None)
            .OrderByDescending(b => b.Updated)
            .Select(b => new
            {
                b.Id, b.Name, b.Access,
                b.Created, b.Updated,
                owner = b.Owner.Name, b.OwnerId,

                count = b.Pages.Count,
                first = b.Pages
                    .OrderBy(p => p.Created)
                    .Select(p => new { p.Id, p.Preview })
                    .First(),

                member = b.Members
                    .Where(m => m.GuestId == id)
                    .Select(m => new { m.Access, m.Visited })
                    .FirstOrDefault()
            })
            .ToListAsync();

        var onlineByBoard = live.OnlineByBoard();

        var result = rows.Select(b =>
        {
            var rights = b.member?.Access ?? b.Access;
            if (b.OwnerId == id)
                rights = Rights.All;

            return new
            {
                b.Id, b.Name, b.Created, b.Updated,
                b.owner, b.OwnerId,
                b.count, b.first,
                access = b.Access, rights,
                visited = b.member?.Visited,
                online = onlineByBoard.GetValueOrDefault(b.Id, 0)
            };
        });

        return Results.Ok(result);
    }

    static async Task<IResult> Create(Database db, HttpContext http, BoardUpdate input)
    {
        var me = await db.Current(http);
        if (me == null)
            return Results.Unauthorized();

        if (!Public(input.Access) || input.Name?.Length > 80)
            return Results.BadRequest();

        var name = "Untitled board";
        if (!string.IsNullOrWhiteSpace(input.Name))
            name = input.Name.Trim();

        var board = new Board { Owner = me, Access = input.Access!.Value, Name = name };
        board.Pages.Add(new Page { Name = "Page 1" });
        board.Members.Add(new Member { Guest = me, Visited = DateTime.UtcNow });

        db.Boards.Add(board);
        db.Log(board, me, "Created board");
        await db.SaveChangesAsync();

        return Results.Ok(new { board.Id });
    }

    static async Task<IResult> History(Guid id, Database db, HttpContext http, long? before)
    {
        var user = await db.Current(http);
        var board = await db.Boards
            .Include(b => b.Members)
            .SingleOrDefaultAsync(b => b.Id == id);

        if (user == null || board == null || board.For(user.Id) == Rights.None)
            return Results.StatusCode(403);

        var until = before ?? long.MaxValue;

        var history = await db.Activities
            .Where(a => a.BoardId == id && a.Id < until)
            .OrderByDescending(a => a.Id)
            .Take(100)
            .Select(a => new
            {
                a.Id, a.PageId, a.PageName,
                a.Title, a.Element, a.At,
                actor = new GuestProfile(a.Guest.Id, a.Guest.Name, a.Guest.Color)
            })
            .ToListAsync();

        return Results.Ok(history);
    }

    static async Task<IResult> Preview(Guid page, Database db, HttpContext http)
    {
        var guest = await db.Current(http);
        var user = guest?.Id ?? Guid.Empty;

        var board = await db.Boards
            .Include(b => b.Members)
            .SingleOrDefaultAsync(b => b.Pages.Any(p => p.Id == page));

        if (board == null || board.For(user) == Rights.None)
            return Results.NotFound();

        var thumb = await db.Thumbnails.FindAsync(page);
        if (thumb == null)
            return Results.NotFound();

        return Results.Bytes(thumb.Data, "image/jpeg");
    }

    static async Task<IResult> Details(
        Guid id, Database db, HttpContext http, Collaboration live)
    {
        var user = await db.Current(http);
        if (user == null)
            return Results.Unauthorized();

        var board = await db.Boards
            .AsSplitQuery()
            .Include(b => b.Pages)
            .Include(b => b.Members)
                .ThenInclude(m => m.Guest)
            .SingleOrDefaultAsync(b => b.Id == id);

        if (board == null)
            return Results.NotFound();

        var rights = board.For(user.Id);
        if (rights == Rights.None)
            return Results.Ok(new { rights, pending = board.Find(user.Id)?.Pending == true });

        var manager = rights.HasFlag(Rights.Manage);
        var online = live.Online(id);

        var pages = board.Pages
            .OrderBy(p => p.Created)
            .Select(p => new { p.Id, p.Name, p.Preview, online = live.Online(id, p.Id) });

        var people = board.Members
            .Where(m => manager || online.Contains(m.GuestId) ||
                m.GuestId == user.Id || m.GuestId == board.OwnerId)
            .Select(m =>
            {
                var profile = m.Guest.ToProfile();

                return new
                {
                    profile.Id, profile.Name, profile.Color,
                    access = manager ? m.Access : null,
                    pending = manager && m.Pending,
                    online = online.Contains(m.GuestId)
                };
            });

        return Results.Ok(new
        {
            board.Name, board.Id, board.OwnerId,
            board.Access, rights, board.Updated,
            expires = user.Id == board.OwnerId ? board.Expires : null,
            pages, people
        });
    }

    static async Task<IResult> Update(
        Guid id, string action, BoardUpdate input,
        Database db, HttpContext http, Collaboration live)
    {
        var me = await db.Current(http);
        if (me == null)
            return Results.Unauthorized();

        await using var tx = await db.Database.BeginTransactionAsync();
        await db.Database.ExecuteSqlInterpolatedAsync($"SELECT 1 FROM \"Boards\" WHERE \"Id\"={id} FOR UPDATE");
        var board = await db.Boards
            .AsSplitQuery()
            .Include(b => b.Members)
            .Include(b => b.Pages)
            .SingleOrDefaultAsync(b => b.Id == id);

        if (board == null)
            return Results.NotFound();

        var owner = board.OwnerId == me.Id;
        var rights = board.For(me.Id);
        var member = board.Find(me.Id);
        var page = board.Pages.Find(p => p.Id == input.Page);

        var name = input.Name?.Trim() ?? "";
        var validName = name.Length > 0 && name.Length <= 80;

        var manager = rights.HasFlag(Rights.Manage);
        var pages = rights.HasFlag(Rights.Pages);
        var editor = rights.HasFlag(Rights.Edit);

        var denied = Results.StatusCode(403);
        object result = new { };

        switch (action)
        {
            case "visit" when rights != 0:
            case "request" when rights == 0:
                if (member == null)
                {
                    member = new Member { Guest = me };
                    board.Members.Add(member);
                }

                if (action == "visit")
                    member.Visited = DateTime.UtcNow;
                else
                    member.Pending = true;

                break;

            case "access" when manager && Public(input.Access):
                board.Access = input.Access!.Value;
                db.Log(board, me, "Changed general access");
                break;

            case "role" when manager && input.User is Guid guest &&
                guest != board.OwnerId && guest != me.Id && Valid(input.Access):
                var roleError = await SetRole(guest);
                if (roleError != null)
                    return roleError;

                break;

            case "rename" when owner && validName:
                board.Name = name;
                db.Log(board, me, "Renamed board to " + name);
                break;

            case "recovery" when owner:
                var token = Database.Token();
                board.Recovery = Database.Hash(token);
                board.Expires = DateTime.UtcNow.AddDays(30);
                result = new { token };
                break;

            case "revoke" when owner:
                board.Recovery = null;
                board.Expires = null;
                break;

            case "recover":
                var recoveryError = Recover();
                if (recoveryError != null)
                    return recoveryError;

                break;

            case "add" when pages:
                var next = new Page { Name = validName ? name : $"Page {board.Pages.Count + 1}" };
                board.Pages.Add(next);
                db.Entry(next).State = EntityState.Added;
                db.Log(board, me, "Added page", next);
                result = new { next.Id };
                break;

            case "title" when pages && page != null && validName:
                page.Name = name;
                db.Log(board, me, "Renamed page", page);
                break;

            case "remove" when pages && page != null:
                if (board.Pages.Count <= 1)
                    return Results.Conflict("Keep at least one page.");

                db.Log(board, me, "Removed page", page);
                board.Pages.Remove(page);
                db.Pages.Remove(page);
                break;

            case "activity" when editor && page != null && validName && !(input.Element?.Length > 128):
                db.Log(board, me, name, page, input.Element);
                break;

            case "preview" when editor && page != null && input.Image != null &&
                input.Image.Length > 4 && input.Image.Length < 350000:
                var previewError = await SavePreview(page, input.Image);
                if (previewError != null)
                    return previewError;

                break;

            default:
                return denied;
        }

        await db.SaveChangesAsync();
        await tx.CommitAsync();

        if (action is "role" or "access" or "remove" or "recover")
            live.Refresh(board);

        return Results.Ok(result);

        async Task<IResult?> SetRole(Guid guest)
        {
            var target = board.Find(guest);
            if (target == null)
                return Results.NotFound();

            target.Access = input.Access;
            target.Pending = false;

            var guestName = (await db.Guests.FindAsync(guest))?.Name ?? "unknown";
            db.Log(board, me, "Updated access for " + guestName);

            return null;
        }

        IResult? Recover()
        {
            if (input.Token?.Length != 64 ||
                board.Recovery != Database.Hash(input.Token) ||
                !(board.Expires > DateTime.UtcNow))
                return Results.BadRequest("This recovery link is invalid, expired or already used.");

            if (member == null)
            {
                member = new Member { Guest = me };
                board.Members.Add(member);
            }

            member.Pending = false;
            member.Access = null;
            member.Visited = DateTime.UtcNow;

            board.OwnerId = me.Id;
            board.Recovery = null;
            board.Expires = null;

            db.Log(board, me, "Recovered board ownership");

            return null;
        }

        async Task<IResult?> SavePreview(Page target, string image)
        {
            byte[] bytes;
            try
            {
                bytes = Convert.FromBase64String(image);
            }
            catch (FormatException)
            {
                return Results.BadRequest();
            }

            if (!bytes.AsSpan().StartsWith(new byte[] { 255, 216, 255 }))
                return Results.BadRequest();

            var thumb = await db.Thumbnails.FindAsync(target.Id);
            if (thumb == null)
                db.Thumbnails.Add(new Thumbnail { Id = target.Id, Data = bytes });
            else
                thumb.Data = bytes;

            target.Preview = DateTime.UtcNow;

            return null;
        }
    }
}
