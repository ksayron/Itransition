using System.Globalization;
using System.Numerics;

internal static class MovieEndpoints
{
    public static void Map(WebApplication app, MovieCatalogue catalogue)
    {
        app.MapGet("/api/movies", (HttpContext http) => GetPage(http, catalogue));
        app.MapGet("/api/movies/{id}", (string id, HttpContext http) => GetMovie(id, http, catalogue));
    }

    private static IResult GetPage(HttpContext http, MovieCatalogue catalogue)
    {
        var settings = catalogue.Settings;
        var query = http.Request.Query;
        var errors = new Dictionary<string, string[]>();

        string? ReadParameter(string name, string fallback)
        {
            if (!query.TryGetValue(name, out var value))
                return fallback;

            if (value.Count != 1)
            {
                errors[name] = ["Parameter must be supplied at most once."];
                return null;
            }

            return value[0];
        }

        string? locale = ReadParameter("locale", settings.DefaultLocale);
        if (locale is null || !catalogue.HasLocale(locale))
            errors.TryAdd("locale", ["Unsupported catalogue locale."]);

        string? seedText = ReadParameter("seed", settings.DefaultSeed);
        if (!MovieCatalogue.TrySeed(seedText, out ulong seed))
            errors.TryAdd("seed", ["Enter a decimal unsigned 64-bit integer."]);

        string? pageText = ReadParameter("page", "1");
        if (!MovieCatalogue.TryPositive(pageText, out BigInteger page))
            errors.TryAdd("page", ["Enter a positive page number."]);

        string? likesText = ReadParameter("likes", settings.DefaultLikes.ToString(CultureInfo.InvariantCulture));
        if (!MovieCatalogue.TryMean(likesText, out decimal likes))
            errors.TryAdd("likes", ["Mean must be between 0 and 10."]);

        string? reviewsText = ReadParameter("reviews", settings.DefaultReviews.ToString(CultureInfo.InvariantCulture));
        if (!MovieCatalogue.TryMean(reviewsText, out decimal reviews))
            errors.TryAdd("reviews", ["Mean must be between 0 and 10."]);

        if (errors.Count != 0)
            return Results.ValidationProblem(errors);

        return Results.Ok(catalogue.Page(locale!, seed, page, likes, reviews));
    }

    private static IResult GetMovie(string id, HttpContext http, MovieCatalogue catalogue)
    {
        if (!catalogue.TryCoordinates(id, out Coordinates? coordinates))
            return InvalidFilmIdentifier();

        var query = http.Request.Query;
        var errors = new Dictionary<string, string[]>();

        string? ReadMean(string name, decimal fallback)
        {
            if (!query.TryGetValue(name, out var values))
                return fallback.ToString(CultureInfo.InvariantCulture);

            return values.Count == 1 ? values[0] : null;
        }

        if (!MovieCatalogue.TryMean(ReadMean("likes", catalogue.Settings.DefaultLikes), out decimal likes))
            errors["likes"] = ["Mean must be between 0 and 10."];

        if (!MovieCatalogue.TryMean(ReadMean("reviews", catalogue.Settings.DefaultReviews), out decimal reviews))
            errors["reviews"] = ["Mean must be between 0 and 10."];

        if (errors.Count > 0)
            return Results.ValidationProblem(errors);

        return Results.Ok(catalogue.Direct(coordinates!, likes, reviews));
    }

    internal static IResult InvalidFilmIdentifier()
    {
        return Results.ValidationProblem(new Dictionary<string, string[]>
        {
            ["id"] = ["Invalid catalogue film identifier."]
        });
    }
}

