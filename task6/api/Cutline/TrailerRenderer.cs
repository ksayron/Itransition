using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

internal sealed class TrailerRenderer : IDisposable
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    private readonly CutlineClient cutline;
    private readonly string cacheDirectory;
    private readonly ILogger<TrailerRenderer> logger;
    private readonly SemaphoreSlim renderLock = new(1, 1);

    public TrailerRenderer(IConfiguration config, IWebHostEnvironment environment,
        CutlineClient cutline, ILogger<TrailerRenderer> logger)
    {
        this.cutline = cutline;
        this.logger = logger;

        string cacheRoot = config["Cutline:Cache"] ??
            Path.Combine(environment.ContentRootPath, ".cache", "cutline");
        cacheDirectory = Path.GetFullPath(cacheRoot);
    }

    public async Task<string> GetAsync(DirectorBrief brief, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(brief.FamilyId))
            throw new InvalidOperationException("A storyboard family is required.");

        byte[] source = JsonSerializer.SerializeToUtf8Bytes(brief, JsonOptions);

        string revision = await cutline.GetRevisionAsync(cancellationToken);
        string cachedVideo = CachePath(source, revision);

        if (CacheMatches(cachedVideo, brief, revision))
            return cachedVideo;

        if (!await renderLock.WaitAsync(TimeSpan.FromSeconds(18), cancellationToken))
            throw new TimeoutException("Trailer generator is busy.");
        try
        {
            revision = await cutline.GetRevisionAsync(cancellationToken);
            cachedVideo = CachePath(source, revision);

            if (CacheMatches(cachedVideo, brief, revision))
                return cachedVideo;

            await RenderAndCacheAsync(source, revision, cachedVideo, brief);

            return cachedVideo;
        }
        finally
        {
            renderLock.Release();
        }
    }

    private async Task RenderAndCacheAsync(byte[] source, string revision, string cachedVideo, DirectorBrief brief)
    {
        Directory.CreateDirectory(cacheDirectory);
        CheckCacheSpace();
        string workDirectory = Path.Combine(cacheDirectory, "job-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(workDirectory);

        try
        {
            await cutline.RequestRenderAsync(source, revision, workDirectory, CancellationToken.None);

            string video = Path.Combine(workDirectory, "trailer.mp4");
            string plan = Path.Combine(workDirectory, "plan.json");
            string report = Path.Combine(workDirectory, "report.json");

            if (!TrailerOutputValidator.Matches(video, plan, report, brief, revision))
                throw new InvalidDataException("Cutline returned invalid output or provenance.");

            if (await cutline.GetRevisionAsync(CancellationToken.None) != revision)
                throw new InvalidDataException("Cutline revision changed during rendering.");

            File.Move(plan, Path.ChangeExtension(cachedVideo, ".plan.json"), true);
            File.Move(report, Path.ChangeExtension(cachedVideo, ".json"), true);
            File.Move(video, cachedVideo, true);
        }
        finally
        {
            try
            {
                Directory.Delete(workDirectory, recursive: true);
            }
            catch (Exception error) when (error is IOException or UnauthorizedAccessException)
            {
                logger.LogWarning(error, "Could not remove temporary Cutline work.");
            }
        }
    }

    private void CheckCacheSpace()
    {
        const long maxCacheBytes = 2L * 1024 * 1024 * 1024;
        const long reserveBytes = 128L * 1024 * 1024;
        const long minFreeBytes = 1024L * 1024 * 1024;

        long used = Directory.EnumerateFiles(cacheDirectory, "*", SearchOption.AllDirectories)
            .Sum(path => new FileInfo(path).Length);

        var drive = new DriveInfo(Path.GetPathRoot(cacheDirectory)!);
        if (used > maxCacheBytes - reserveBytes || drive.AvailableFreeSpace < minFreeBytes + reserveBytes)
            throw new IOException("Trailer cache capacity reached.");
    }

    private string CachePath(byte[] source, string revision)
    {
        string briefHash = Convert.ToHexStringLower(SHA256.HashData(source));
        byte[] keyData = Encoding.UTF8.GetBytes("cutline-http-v1:" + revision + ":" + briefHash);
        string key = Convert.ToHexStringLower(SHA256.HashData(keyData));

        return Path.Combine(cacheDirectory, key + ".mp4");
    }

    private static bool CacheMatches(string video, DirectorBrief brief, string revision)
    {
        string plan = Path.ChangeExtension(video, ".plan.json");
        string report = Path.ChangeExtension(video, ".json");

        return TrailerOutputValidator.Matches(video, plan, report, brief, revision);
    }

    public void Dispose()
    {
        renderLock.Dispose();
    }
}

