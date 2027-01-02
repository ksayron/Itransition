using YDotNet.Server;
using YDotNet.Document;
sealed class Guard : IDocumentManager
{
    private readonly IDocumentManager inner;

    public Guard(IDocumentManager inner)
    {
        this.inner = inner;
    }

    public ValueTask<UpdateResult> ApplyUpdateAsync(DocumentContext c, byte[] update, CancellationToken ct = default)
    {
        if (c.Metadata is Connection connection && connection.CanEdit)
            return inner.ApplyUpdateAsync(c, update, ct);

        return ValueTask.FromResult(new UpdateResult { IsSkipped = true });
    }

    public ValueTask<byte[]> GetUpdateAsync(DocumentContext c, byte[] v, CancellationToken ct = default) =>
        inner.GetUpdateAsync(c, v, ct);

    public ValueTask<byte[]> GetStateVectorAsync(DocumentContext c, CancellationToken ct = default) =>
        inner.GetStateVectorAsync(c, ct);

    public ValueTask<IReadOnlyDictionary<ulong, ConnectedUser>> GetAwarenessAsync(DocumentContext c, CancellationToken ct = default) =>
        inner.GetAwarenessAsync(c, ct);

    public ValueTask PingAsync(DocumentContext c, ulong clock, string? state = null, CancellationToken ct = default) =>
        inner.PingAsync(c, clock, state, ct);

    public ValueTask DisconnectAsync(DocumentContext c, CancellationToken ct = default) =>
        inner.DisconnectAsync(c, ct);

    public ValueTask UpdateDocAsync(DocumentContext c, Action<Doc> act, CancellationToken ct = default) =>
        inner.UpdateDocAsync(c, act, ct);

    public ValueTask CleanupAsync(CancellationToken ct = default) =>
        inner.CleanupAsync(ct);

    public Task StartAsync(CancellationToken ct) =>
        inner.StartAsync(ct);

    public Task StopAsync(CancellationToken ct) =>
        inner.StopAsync(ct);
}
