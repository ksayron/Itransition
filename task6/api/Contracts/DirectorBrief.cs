internal sealed record DirectorBrief(
    string Schema,
    string MovieId,
    string Version,
    string Locale,
    string Seed,
    string Index,
    string Genre,
    string Title,
    string Teaser,
    DirectorBeat[] Beats,
    string FamilyId);

internal sealed record DirectorBeat(int Number, string Role, int[] Requires, string[] Facts);

