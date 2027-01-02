sealed class Connection
{
    private readonly HttpContext http;

    public Guid Board { get; }
    public Guid Page { get; }
    public Guid User { get; }
    public volatile bool CanEdit;

    public Connection(Guid board, Guid page, Guid user, Rights access, HttpContext http)
    {
        Board = board;
        Page = page;
        User = user;
        CanEdit = access.HasFlag(Rights.Edit);
        this.http = http;
    }

    public void Close()
    {
        CanEdit = false;
        http.Abort();
    }
}
