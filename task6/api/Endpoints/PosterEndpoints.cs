internal static class PosterEndpoints
{
    public static void Map(WebApplication app, MovieCatalogue catalogue, RagPosters posters)
    {
        app.MapGet("/api/movies/{id}/poster", (string id, bool? thumbnail) =>
            GetPoster(id, thumbnail, catalogue, posters));
    }

    private static IResult GetPoster(string id, bool? thumbnail, MovieCatalogue catalogue, RagPosters posters)
    {
        if (!catalogue.TryCoordinates(id, out Coordinates? coordinates))
            return MovieEndpoints.InvalidFilmIdentifier();

        var film = catalogue.Direct(coordinates!, 0, 0);
        byte[] frame = posters.Find(catalogue.Version, coordinates!, film.GenreId);

        if (thumbnail == true)
            return Results.File(frame, "image/jpeg");

        ulong variantKey = CatalogueRandom.Key(catalogue.Version, coordinates!.Locale, coordinates.Seed,
            coordinates.Index, "key-art", film.GenreId);
        int variation = (int)(variantKey % 4);
        string svg = KeyArt.Render(film, frame, variation);

        return Results.Content(svg, "image/svg+xml; charset=utf-8");
    }
}
