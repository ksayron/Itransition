using YDotNet.Server;
using YDotNet.Server.WebSockets;
sealed class InstallGuard : IDocumentCallback
{
    private readonly YDotNetSocketMiddleware socket;

    public InstallGuard(YDotNetSocketMiddleware socket)
    {
        this.socket = socket;
    }

    public ValueTask OnInitializedAsync(IDocumentManager manager) => socket.OnInitializedAsync(new Guard(manager));
}
