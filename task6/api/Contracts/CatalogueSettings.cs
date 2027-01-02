public sealed record CatalogueSettings(
    string DefaultLocale,
    string DefaultSeed,
    decimal DefaultLikes,
    decimal DefaultReviews,
    int FirstYear,
    int LastYear,
    LocaleSettings[] Locales);

public sealed record LocaleSettings(
    string Locale,
    string Label,
    string Faker,
    Dictionary<string, string> Genres);

