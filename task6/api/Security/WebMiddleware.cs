using System.Net;

internal static class WebMiddleware
{
    public static bool LoopbackListeners(IEnumerable<string> urls)
    {
        var addresses = urls.ToArray();
        return addresses.Length > 0 && addresses.All(url =>
            Uri.TryCreate(url, UriKind.Absolute, out var address) && address.IsLoopback);
    }

    private static bool LoopbackIp(IPAddress? address)
    {
        if (address?.IsIPv4MappedToIPv6 == true)
            address = address.MapToIPv4();

        return address is not null && IPAddress.IsLoopback(address);
    }

    public static void Configure(WebApplication app)
    {
        app.Use(async (http, next) =>
        {
            if (http.Request.Path.StartsWithSegments("/api"))
                http.Response.Headers.CacheControl = "no-store";

            if (!LoopbackListeners(app.Urls) ||
                !LoopbackIp(http.Connection.LocalIpAddress) ||
                !LoopbackIp(http.Connection.RemoteIpAddress))
            {
                http.Response.StatusCode = 403;
                return;
            }

            await next();
        });
    }
}
