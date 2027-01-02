using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.EntityFrameworkCore;
using YDotNet.Server;
using YDotNet.Server.EntityFramework;
using YDotNet.Server.WebSockets;

var builder = WebApplication.CreateBuilder(args);
var connection = builder.Configuration.GetConnectionString("Boards")
    ?? throw new InvalidOperationException(
        "ConnectionStrings:Boards not configured. Set ConnectionStrings__Boards or appsettings.Development.json.");

builder.Services.AddDbContextFactory<Database>(options => options.UseNpgsql(connection));

builder.Services.AddSingleton<Collaboration>();

builder.Services.AddYDotNet()
    .AutoCleanup()
    .AddWebSockets(options =>
    {
        options.OnAuthenticateAsync = (http, context) =>
        {
            context.Metadata = http.Items[typeof(Connection)];
            return Task.CompletedTask;
        };
    })
    .AddCallback<InstallGuard>()
    .AddEntityFrameworkStorage<Database>();

var app = builder.Build();

await using (var scope = app.Services.CreateAsyncScope())
{
    await scope.ServiceProvider.GetRequiredService<Database>().Database.EnsureCreatedAsync();
}

app.UseForwardedHeaders(new ForwardedHeadersOptions
{
    ForwardedHeaders = ForwardedHeaders.XForwardedFor |
        ForwardedHeaders.XForwardedProto |
        ForwardedHeaders.XForwardedHost
});

app.UseWebSockets();

app.Use(async (http, next) =>
{
    var request = http.Request;

    if (request.Path.StartsWithSegments("/api") || request.Path.StartsWithSegments("/sync"))
    {
        http.Response.Headers.CacheControl = "no-store";

        if (request.Headers.Origin.Count > 0 &&
            (!Uri.TryCreate(request.Headers.Origin, UriKind.Absolute, out var origin) ||
             !string.Equals(origin.Authority, request.Host.Value, StringComparison.OrdinalIgnoreCase)))
        {
            http.Response.StatusCode = 403;
            return;
        }
    }

    await next();
});

app.UseStaticFiles();

app.Map("/sync/{page:guid}", (Guid page, HttpContext http, Database db,
    Collaboration live, YDotNetSocketMiddleware socket) => live.Connect(page, http, db, socket));

app.MapGuests();
app.MapBoards();

app.MapFallback("/api/{**path}", () => Results.NotFound());
app.MapFallbackToFile("index.html");

app.Run();
