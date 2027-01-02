public sealed record Movie(
    string Id,
    string Index,
    string Title,
    string Genre,
    string GenreId,
    int Year,
    string[] Cast,
    string Description,
    int Likes,
    MovieReview[] Reviews,
    string PosterUrl);

public sealed record MovieReview(string Author, string Text);

