public sealed record MoviesPage(
    string Version,
    string Locale,
    string Seed,
    string Page,
    int PageSize,
    decimal Likes,
    decimal Reviews,
    Movie[] Movies);

