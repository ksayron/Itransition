using System.Globalization;
using System.Numerics;
using System.Text.Json;

public sealed class MovieCatalogue
{
    public const int PageSize = 10;
    private static readonly CultureInfo Culture = CultureInfo.InvariantCulture;

    private readonly Dictionary<string, LocaleResource> regions;
    private readonly Dictionary<string, LocaleSettings> settingsByLocale;
    private readonly TitleLanes titleLanes;
    private readonly FamilySelection familySelection;
    private readonly MovieGenerator generator;

    public string Version { get; }
    public CatalogueSettings Settings { get; }

    public MovieCatalogue(Catalogue resources, CatalogueSettings settings)
    {
        CanonPolicy.Validate(resources);

        Version = resources.Version;
        Settings = settings;

        titleLanes = new TitleLanes(resources);

        regions = resources.Locales.ToDictionary(region => region.Locale, StringComparer.Ordinal);
        settingsByLocale = settings.Locales.ToDictionary(locale => locale.Locale, StringComparer.Ordinal);

        ValidateSettings();

        familySelection = new FamilySelection(Version);
        generator = new MovieGenerator(Version, settings, familySelection, titleLanes);
    }

    private void ValidateSettings()
    {
        if (!regions.Keys.ToHashSet().SetEquals(settingsByLocale.Keys) ||
            !regions.ContainsKey(Settings.DefaultLocale))
        {
            throw new InvalidDataException("Locale resource and settings disagree.");
        }

        if (!IsIdComponent(Version) || Settings.DefaultLikes is < 0 or > 10 ||
            Settings.DefaultReviews is < 0 or > 10 || !TrySeed(Settings.DefaultSeed, out _) ||
            Settings.FirstYear < 1800 || Settings.FirstYear > Settings.LastYear)
        {
            throw new InvalidDataException("Catalogue settings are invalid.");
        }

        foreach (var region in regions.Values)
        {
            if (!IsIdComponent(region.Locale) || region.Families.Length < PageSize)
                throw new InvalidDataException("At least ten distinct families per locale required.");

            var config = settingsByLocale[region.Locale];
            if (region.Families.Any(family => !config.Genres.ContainsKey(family.Genre)))
            {
                throw new InvalidDataException("Locale metadata incomplete.");
            }

            _ = MovieGenerator.NameFor(config, 0);
        }
    }

    public static MovieCatalogue Load(string root)
    {
        var options = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };

        var data = JsonSerializer.Deserialize<Catalogue>(
            File.ReadAllText(Path.Combine(root, "catalogue.json")), options)
            ?? throw new InvalidDataException("Empty catalogue.");

        var config = JsonSerializer.Deserialize<CatalogueSettings>(
            File.ReadAllText(Path.Combine(root, "settings.json")), options)
            ?? throw new InvalidDataException("Empty settings.");

        return new MovieCatalogue(data, config);
    }

    public bool HasLocale(string locale) => regions.ContainsKey(locale);

    public LocaleSettings Locale(string locale) => settingsByLocale[locale];

    public static bool TrySeed(string? text, out ulong value)
    {
        value = 0;

        if (string.IsNullOrEmpty(text) || !text.All(char.IsAsciiDigit))
            return false;

        return ulong.TryParse(text, NumberStyles.None, Culture, out value);
    }

    public static bool TryPositive(string? text, out BigInteger value)
    {
        value = 0;

        if (string.IsNullOrEmpty(text) || !text.All(char.IsAsciiDigit))
            return false;

        return BigInteger.TryParse(text, NumberStyles.None, Culture, out value) && value > 0;
    }

    public static bool TryMean(string? text, out decimal value)
    {
        value = 0;

        if (string.IsNullOrEmpty(text) ||
            !text.All(character => char.IsAsciiDigit(character) || character is '.' or ','))
        {
            return false;
        }

        return decimal.TryParse(text.Replace(',', '.'), NumberStyles.AllowDecimalPoint, Culture, out value) &&
            value is >= 0 and <= 10;
    }

    private static bool IsIdComponent(string value)
    {
        return !string.IsNullOrEmpty(value) &&
            value.All(character => char.IsAsciiLetterOrDigit(character) || character is '-' or '_');
    }

    internal static string MovieId(string version, string locale, ulong seed, BigInteger index)
    {
        return FormattableString.Invariant($"{version}~{locale}~{seed}~{index}");
    }

    public bool TryCoordinates(string id, out Coordinates? coordinates)
    {
        coordinates = null;

        string[] parts = id.Split('~');
        if (parts.Length != 4 || parts[0] != Version || !HasLocale(parts[1]))
            return false;

        if (!TrySeed(parts[2], out ulong seed) || !TryPositive(parts[3], out BigInteger index))
            return false;

        if (id != MovieId(Version, parts[1], seed, index))
            return false;

        coordinates = new Coordinates(parts[1], seed, index);
        return true;
    }

    public MoviesPage Page(string locale, ulong seed, BigInteger page, decimal likes, decimal reviews)
    {
        if (page <= 0 || likes is < 0 or > 10 || reviews is < 0 or > 10)
            throw new ArgumentOutOfRangeException(nameof(page));

        var region = regions[locale];
        var config = settingsByLocale[locale];
        var families = familySelection.SelectFamilies(region, seed, page);

        BigInteger start = (page - 1) * PageSize + 1;
        var usedTitles = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var usedDescriptions = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        Movie[] movies = new Movie[PageSize];
        for (int slot = 0; slot < PageSize; slot++)
        {
            movies[slot] = generator.Generate(region, config, seed, start + slot,
                families[slot], likes, reviews, usedTitles, usedDescriptions);
        }

        return new MoviesPage(Version, locale, seed.ToString(Culture), page.ToString(Culture),
            PageSize, likes, reviews, movies);
    }

    public Movie Direct(Coordinates coordinates, decimal likes, decimal reviews)
    {
        BigInteger page = (coordinates.Index - 1) / PageSize + 1;
        int slot = (int)((coordinates.Index - 1) % PageSize);

        return Page(coordinates.Locale, coordinates.Seed, page, likes, reviews).Movies[slot];
    }

    internal DirectorBrief ExportDirector(Coordinates coordinates)
    {
        var region = regions[coordinates.Locale];

        BigInteger page = (coordinates.Index - 1) / PageSize + 1;
        int slot = (int)((coordinates.Index - 1) % PageSize);

        var family = familySelection.SelectFamilies(region, coordinates.Seed, page)[slot];
        var (variant, _) = familySelection.SelectVariant(region, coordinates.Seed, coordinates.Index, family);
        var movie = Direct(coordinates, 0, 0);

        return DirectorBriefFactory.Create(Version, coordinates, movie, family, variant);
    }
}

