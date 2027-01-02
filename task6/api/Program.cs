using Microsoft.AspNetCore.RateLimiting;

var builder = WebApplication.CreateBuilder(args);

string urls = builder.Configuration["urls"] ?? "http://127.0.0.1:8782";
if (!WebMiddleware.LoopbackListeners(urls.Split(';', StringSplitOptions.RemoveEmptyEntries)))
    throw new InvalidOperationException("The API must listen on loopback.");

builder.WebHost.UseUrls(urls);

string resourcesRoot = Path.Combine(builder.Environment.ContentRootPath, "Resources");
var catalogue = MovieCatalogue.Load(resourcesRoot);

string assetRoot = Path.GetFullPath(builder.Configuration["Posters:AssetRoot"] ??
    Path.Combine(builder.Environment.ContentRootPath, "..", "..", "..", "Cutline", "assets"));
var genres = catalogue.Settings.Locales.SelectMany(locale => locale.Genres.Keys).Distinct();
var posters = new RagPosters(assetRoot, genres);

builder.Services.AddSingleton<CutlineClient>();
builder.Services.AddSingleton<TrailerRenderer>();

builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.AddConcurrencyLimiter("trailers", limiter =>
    {
        limiter.PermitLimit = 4;
        limiter.QueueLimit = 0;
    });
});

var app = builder.Build();

WebMiddleware.Configure(app);

app.UseDefaultFiles();
app.UseStaticFiles();
app.UseRouting();
app.UseRateLimiter();

CatalogueEndpoints.Map(app, catalogue);
MovieEndpoints.Map(app, catalogue);
PosterEndpoints.Map(app, catalogue, posters);
TrailerEndpoints.Map(app, catalogue);

app.Run();
