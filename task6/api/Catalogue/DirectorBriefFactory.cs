using System.Globalization;

internal static class DirectorBriefFactory
{
    public static DirectorBrief Create(string version, Coordinates coordinates, Movie movie,
        Family family, Variant variant)
    {
        var canon = CanonPolicy.Assemble(family, variant);
        var selected = canon
            .Where(scene => scene.Role != "ending" && scene.Facts.Any(fact => fact.Visibility == "teaser"))
            .ToArray();

        var sceneNumbers = new Dictionary<string, int>();
        for (int i = 0; i < selected.Length; i++)
            sceneNumbers.Add(selected[i].Id, i + 1);

        var beats = new DirectorBeat[selected.Length];
        for (int i = 0; i < selected.Length; i++)
        {
            var scene = selected[i];

            int[] dependencies = scene.DependsOn
                .Where(sceneNumbers.ContainsKey)
                .Select(id => sceneNumbers[id])
                .ToArray();

            string[] facts = scene.Facts
                .Where(fact => fact.Visibility == "teaser")
                .Select(fact => fact.Canon)
                .ToArray();

            beats[i] = new DirectorBeat(sceneNumbers[scene.Id], scene.Role, dependencies, facts);
        }

        var brief = new DirectorBrief(
            "director-bridge-v1",
            movie.Id,
            version,
            coordinates.Locale,
            coordinates.Seed.ToString(CultureInfo.InvariantCulture),
            movie.Index,
            movie.GenreId,
            movie.Title,
            movie.Description,
            beats,
            family.Id);

        var privateMarkers = family.CommonScenes
            .Concat(family.Variants.SelectMany(branch => branch.Scenes))
            .SelectMany(scene => scene.Facts)
            .Where(fact => fact.Visibility == "private")
            .SelectMany(fact => fact.LeakMarkers);

        foreach (string text in beats.SelectMany(beat => beat.Facts).Append(brief.Title).Append(brief.Teaser))
        {
            if (privateMarkers.Any(marker => text.Contains(marker, StringComparison.OrdinalIgnoreCase)))
                throw new InvalidDataException("Unsafe teaser facts; director export refused.");
        }

        return brief;
    }
}

