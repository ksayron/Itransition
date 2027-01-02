using System.Globalization;
using System.Numerics;
using Bogus;
using Bogus.DataSets;

internal sealed class MovieGenerator
{
    private readonly string version;
    private readonly CatalogueSettings settings;
    private readonly FamilySelection familySelection;
    private readonly TitleLanes titleLanes;

    public MovieGenerator(string version, CatalogueSettings settings, FamilySelection familySelection, TitleLanes titleLanes)
    {
        this.version = version;
        this.settings = settings;
        this.familySelection = familySelection;
        this.titleLanes = titleLanes;
    }

    public Movie Generate(LocaleResource region, LocaleSettings config, ulong seed, BigInteger index,
        Family family, decimal likeMean, decimal reviewMean, HashSet<string> usedTitles, HashSet<string> usedDescriptions)
    {
        var (variant, occurrence) = familySelection.SelectVariant(region, seed, index, family);
        var scenes = CanonPolicy.Assemble(family, variant);

        ulong Seeded(string domain, string id) =>
            CatalogueRandom.Key(version, region.Locale, seed, index, domain, id);

        string title = titleLanes.Choose(version, region.Locale, family.Id, seed, occurrence);
        if (!usedTitles.Add(title))
            throw new InvalidDataException("Title lane collision within page.");

        string description = SelectDescription(family, variant, scenes, usedDescriptions, Seeded);

        int likes = CatalogueRandom.Count(likeMean, Seeded("like-count", ""));
        int reviewCount = CatalogueRandom.Count(reviewMean, Seeded("review-count", ""));

        var reviewTexts = ReviewTexts(family, variant, scenes, Seeded);
        var usedPeople = new HashSet<string>(StringComparer.Ordinal);

        string[] cast = new string[3];
        for (int i = 0; i < cast.Length; i++)
            cast[i] = UniqueName("actor", i + 1, region, config, usedPeople, Seeded);

        var reviews = new MovieReview[reviewCount];
        for (int i = 0; i < reviewCount; i++)
        {
            string author = UniqueName("review-author", i + 1, region, config, usedPeople, Seeded);
            reviews[i] = new MovieReview(author, reviewTexts[i]);
        }

        string id = MovieCatalogue.MovieId(version, region.Locale, seed, index);
        int yearCount = settings.LastYear - settings.FirstYear + 1;
        int year = settings.FirstYear + (int)(Seeded("year", "") % (ulong)yearCount);

        return new Movie(
            id,
            index.ToString(CultureInfo.InvariantCulture),
            title,
            config.Genres[family.Genre],
            family.Genre,
            year,
            cast,
            description,
            likes,
            reviews,
            $"/api/movies/{id}/poster");
    }

    private static string SelectDescription(Family family, Variant variant, Scene[] scenes,
        HashSet<string> used, Func<string, string, ulong> seeded)
    {
        string[] options = CanonPolicy.Candidates(family, variant, "synopsis")
            .OrderBy(copy => seeded("synopsis", copy.Id))
            .ThenBy(copy => copy.Id, StringComparer.Ordinal)
            .Select(copy => CanonPolicy.Render(family, scenes, variant, copy))
            .ToArray();

        foreach (string text in options)
        {
            if (used.Add(text))
                return text;
        }

        return options[0];
    }

    private static List<string> ReviewTexts(Family family, Variant variant,
        Scene[] scenes, Func<string, string, ulong> seeded)
    {
        var reviewsByVoice = CanonPolicy.Candidates(family, variant, "review")
            .GroupBy(copy => copy.Voice!)
            .OrderBy(group => seeded("review-voice", group.Key))
            .ThenBy(group => group.Key, StringComparer.Ordinal)
            .Select(group => group
                .OrderBy(copy => seeded("review-copy", copy.Id))
                .ThenBy(copy => copy.Id, StringComparer.Ordinal)
                .ToArray())
            .ToArray();

        var textOptions = new List<string>();
        var seen = new HashSet<string>(StringComparer.Ordinal);

        int roundCount = reviewsByVoice.Max(group => group.Length);
        for (int round = 0; round < roundCount; round++)
        {
            foreach (var voice in reviewsByVoice)
            {
                if (round >= voice.Length)
                    continue;

                string text = CanonPolicy.Render(family, scenes, variant, voice[round]);
                if (seen.Add(text))
                    textOptions.Add(text);
            }
        }

        if (textOptions.Count < 10)
            throw new InvalidDataException("Insufficient unique review options.");

        return textOptions;
    }

    private static string UniqueName(string purpose, int number, LocaleResource region, LocaleSettings config,
        HashSet<string> usedPeople, Func<string, string, ulong> seeded)
    {
        for (int attempt = 0; attempt < 50; attempt++)
        {
            ulong key = seeded(purpose, FormattableString.Invariant($"{number}:{attempt}"));
            string name = NameFor(config, key);

            if (usedPeople.Add(name))
                return name;
        }

        foreach (string name in region.Names.Order(StringComparer.Ordinal))
        {
            if (usedPeople.Add(name))
                return name;
        }

        throw new InvalidDataException("Not enough unique names.");
    }

    internal static string NameFor(LocaleSettings config, ulong key)
    {
        int seed = unchecked((int)(key ^ (key >> 32)));
        var names = new Name(config.Faker) { Random = new Randomizer(seed) };

        Name.Gender gender = (key & 1UL) == 1UL ? Name.Gender.Male : Name.Gender.Female;

        return names.FirstName(gender) + " " + names.LastName(gender);
    }
}

