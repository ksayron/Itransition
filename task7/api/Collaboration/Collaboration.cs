using System.Collections.Concurrent;
using Microsoft.EntityFrameworkCore;
using YDotNet.Server.WebSockets;
sealed class Collaboration
{
    readonly ConcurrentDictionary<Connection, byte> connections = new();
    public Guid[] Online(Guid board, Guid? page = null) => connections.Keys
        .Where(c => c.Board == board && (page == null || page == c.Page))
        .Select(c => c.User)
        .Distinct()
        .ToArray();
    public Dictionary<Guid, int> OnlineByBoard() => connections.Keys
        .GroupBy(c => c.Board)
        .ToDictionary(g => g.Key, g => g.Select(c => c.User).Distinct().Count());
    public void Refresh(Board board)
    {
        foreach (var c in connections.Keys.Where(c => c.Board == board.Id))
        {
            var rights = board.For(c.User);
            if (!board.Pages.Any(p => p.Id == c.Page) || !rights.HasFlag(Rights.View)
                || rights.HasFlag(Rights.Edit) != c.CanEdit)
                c.Close();
        }
    }
    public async Task Connect(Guid page, HttpContext http, Database db, YDotNetSocketMiddleware socket)
    {   
        var user = await db.Current(http);
        if (user == null)
        {
            http.Response.StatusCode = 403;
            return;
        }
        
        var board = await db.Boards
            .Include(b => b.Members)
            .SingleOrDefaultAsync(b => b.Pages.Any(p => p.Id == page));

        if (board == null || !board.For(user.Id).HasFlag(Rights.View))
        {
            http.Response.StatusCode = 403;
            return;
        }
        var connection = new Connection(board.Id, page, user.Id, board.For(user.Id), http);
        http.Items[typeof(Connection)] = connection;
        connections.TryAdd(connection, 0);
        

        try
        {   
            var fresh = await db.Boards
                .AsNoTracking()
                .Include(b => b.Members)
                .SingleOrDefaultAsync(b => b.Pages.Any(p => p.Id == page));
            if (fresh == null || fresh.For(user.Id) != board.For(user.Id))
            {
                http.Response.StatusCode = 403;
                return;
            }
            await socket.InvokeAsync(http, page.ToString());
        }
        finally
        {
            connections.TryRemove(connection, out _);
        }
    }
}
