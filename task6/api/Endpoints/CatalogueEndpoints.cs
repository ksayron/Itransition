using System.Buffers.Binary;
using System.Globalization;
using System.Security.Cryptography;

internal static class CatalogueEndpoints
{
    public static void Map(WebApplication app, MovieCatalogue catalogue)
    {
        app.MapGet("/api/catalogue", () => GetCatalogue(catalogue));
        app.MapGet("/api/seed", GenerateSeed);
    }

    private static IResult GetCatalogue(MovieCatalogue catalogue)
    {
        var settings = catalogue.Settings;

        return Results.Ok(new
        {
            version = catalogue.Version,
            trailerMode = "public-rag-demo",
            assetProfile = "public-rag",
            pageSize = MovieCatalogue.PageSize,
            locales = settings.Locales.Select(locale => new { locale.Locale, locale.Label, locale.Genres }),
            defaults = new
            {
                locale = settings.DefaultLocale,
                seed = settings.DefaultSeed,
                likes = settings.DefaultLikes,
                reviews = settings.DefaultReviews
            }
        });
    }

    private static IResult GenerateSeed()
    {
        byte[] bytes = RandomNumberGenerator.GetBytes(8);
        ulong seed = BinaryPrimitives.ReadUInt64BigEndian(bytes);

        return Results.Ok(new { seed = seed.ToString(CultureInfo.InvariantCulture) });
    }
}

