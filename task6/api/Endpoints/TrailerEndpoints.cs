internal static class TrailerEndpoints
{
    public static void Map(WebApplication app, MovieCatalogue catalogue)
    {
        var endpoint = app.MapGet("/api/movies/{id}/trailer",
            (string id, HttpContext http, TrailerRenderer renderer, ILogger<Program> logger) =>
                GetTrailer(id, http, catalogue, renderer, logger));

        endpoint.RequireRateLimiting("trailers");
    }

    private static async Task<IResult> GetTrailer(string id, HttpContext http, MovieCatalogue catalogue,
        TrailerRenderer renderer, ILogger<Program> logger)
    {
        if (!catalogue.TryCoordinates(id, out Coordinates? coordinates))
            return Results.NotFound();

        try
        {
            var brief = catalogue.ExportDirector(coordinates!);
            string file = await renderer.GetAsync(brief, http.RequestAborted);

            http.Response.Headers.CacheControl = "no-store";
            http.Response.Headers["X-Trailer-Mode"] = "public-rag-demo";

            return Results.File(file, "video/mp4", enableRangeProcessing: true);
        }
        catch (TimeoutException)
        {
            http.Response.Headers.RetryAfter = "5";
            return Results.Problem("Trailer generator is busy. Please try again.", statusCode: 429);
        }
        catch (OperationCanceledException) when (http.RequestAborted.IsCancellationRequested)
        {
            return Results.StatusCode(499);
        }
        catch (Exception error)
        {
            logger.LogError(error, "Trailer generation failed for {MovieId}", id);
            return Results.Problem("Trailer generation failed. Please try again.", statusCode: 503);
        }
    }
}

