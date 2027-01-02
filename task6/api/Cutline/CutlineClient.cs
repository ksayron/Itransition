using System.IO.Compression;
using System.Net;
using System.Net.Http.Headers;
using System.Text.Json;

internal sealed class CutlineClient : IDisposable
{
    internal const int MaxVideoBytes = 48 * 1024 * 1024;
    internal const int MaxJsonBytes = 1024 * 1024;
    private const int MaxZipBytes = 64 * 1024 * 1024;

    private readonly HttpClient client;

    public CutlineClient(IConfiguration configuration)
    {
        string endpoint = configuration["Cutline:BaseUrl"] ?? "http://127.0.0.1:18780";
        if (!Uri.TryCreate(endpoint, UriKind.Absolute, out var address) ||
            address.Scheme != "http" ||
            !IPAddress.TryParse(address.Host.Trim('[', ']'), out var ip) ||
            !IPAddress.IsLoopback(ip) ||
            address.AbsolutePath != "/" ||
            address.Query.Length != 0 ||
            address.Fragment.Length != 0 ||
            address.UserInfo.Length != 0)
        {
            throw new InvalidOperationException("Cutline:BaseUrl must be an HTTP loopback origin.");
        }

        client = new HttpClient(new HttpClientHandler
        {
            AllowAutoRedirect = false,
            UseProxy = false
        })
        {
            BaseAddress = address,
            Timeout = Timeout.InfiniteTimeSpan
        };
    }

    public async Task<string> GetRevisionAsync(CancellationToken cancellationToken)
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(TimeSpan.FromSeconds(4));

        using var response = await client.GetAsync("health",
            HttpCompletionOption.ResponseHeadersRead, timeout.Token);
        response.EnsureSuccessStatusCode();

        await using var stream = await response.Content.ReadAsStreamAsync(timeout.Token);
        using var buffer = new MemoryStream();
        await CopyLimitedAsync(stream, buffer, 4096, timeout.Token);

        using var document = JsonDocument.Parse(buffer.ToArray());
        var health = document.RootElement;
        string? revision = health.GetProperty("revision").GetString();

        if (health.GetProperty("status").GetString() != "ok" ||
            health.GetProperty("service").GetString() != "cutline" ||
            health.GetProperty("version").GetString() != "1.0.0" ||
            !TrailerOutputValidator.IsSha256(revision))
        {
            throw new InvalidDataException("Unexpected Cutline health response.");
        }

        return revision!;
    }

    public async Task RequestRenderAsync(byte[] source, string revision, string workDirectory,
        CancellationToken cancellationToken)
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(TimeSpan.FromSeconds(75));

        using var request = new HttpRequestMessage(HttpMethod.Post, "v1/render");
        request.Content = new ByteArrayContent(source);
        request.Content.Headers.ContentType = new MediaTypeHeaderValue("application/json");

        using var response = await client.SendAsync(request,
            HttpCompletionOption.ResponseHeadersRead, timeout.Token);
        response.EnsureSuccessStatusCode();

        if (response.Content.Headers.ContentType?.MediaType != "application/zip" ||
            response.Content.Headers.ContentLength is > MaxZipBytes ||
            !response.Headers.TryGetValues("X-Cutline-Revision", out var revisions) ||
            !revisions.SequenceEqual(new[] { revision }, StringComparer.Ordinal))
        {
            throw new InvalidDataException("Unexpected Cutline bundle response.");
        }

        string archivePath = Path.Combine(workDirectory, "bundle.zip");
        await using (var incoming = await response.Content.ReadAsStreamAsync(timeout.Token))
        await using (var file = File.Create(archivePath))
        {
            await CopyLimitedAsync(incoming, file, MaxZipBytes, timeout.Token);
        }

        await ExtractBundleAsync(archivePath, workDirectory, timeout.Token);
    }

    private static async Task ExtractBundleAsync(string archivePath, string workDirectory, CancellationToken token)
    {
        using var archive = ZipFile.OpenRead(archivePath);

        var limits = new Dictionary<string, int>(StringComparer.Ordinal)
        {
            ["trailer.mp4"] = MaxVideoBytes,
            ["plan.json"] = MaxJsonBytes,
            ["report.json"] = MaxJsonBytes
        };

        if (archive.Entries.Count != limits.Count)
            throw new InvalidDataException("Cutline bundle must contain exactly three files.");

        foreach (var entry in archive.Entries)
        {
            if (!limits.Remove(entry.FullName, out int limit) || entry.Length <= 0 || entry.Length > limit)
                throw new InvalidDataException("Unexpected or oversized Cutline bundle entry.");

            await using var incoming = entry.Open();
            string outputPath = Path.Combine(workDirectory, entry.FullName);
            await using var output = File.Create(outputPath);

            await CopyLimitedAsync(incoming, output, limit, token);

            if (output.Length != entry.Length)
                throw new InvalidDataException("Incomplete Cutline bundle entry.");
        }
    }

    private static async Task CopyLimitedAsync(Stream input, Stream output, int limit, CancellationToken token)
    {
        byte[] buffer = new byte[64 * 1024];
        int total = 0;

        int count;
        while ((count = await input.ReadAsync(buffer, token)) != 0)
        {
            total += count;
            if (total > limit)
                throw new InvalidDataException("Cutline response exceeds its size limit.");

            await output.WriteAsync(buffer.AsMemory(0, count), token);
        }
    }

    public void Dispose()
    {
        client.Dispose();
    }
}

