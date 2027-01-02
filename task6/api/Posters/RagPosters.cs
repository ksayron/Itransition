using System.Security.Cryptography;
using System.Text.Json;

internal sealed class RagPosters
{
    private readonly Dictionary<string, byte[][]> images;

    public RagPosters(string assetRoot, IEnumerable<string> requiredGenres)
    {
        string staging = Path.Combine(assetRoot, "retrieval", "cinema-staging");
        string root = Path.Combine(staging, "poster-preview");

        using var pack = JsonDocument.Parse(File.ReadAllText(Path.Combine(root, "manifest.json")));
        var manifest = pack.RootElement;

        if (manifest.GetProperty("schema").GetString() != "rag-still-posters-private-v1" ||
            !manifest.GetProperty("private_demo_only").GetBoolean() ||
            manifest.GetProperty("active_pool").GetBoolean() ||
            manifest.GetProperty("underlying_rights_independently_verified").GetBoolean())
        {
            throw new InvalidDataException("Invalid private poster pack.");
        }

        var genres = requiredGenres.ToHashSet(StringComparer.Ordinal);
        var groups = new Dictionary<string, List<byte[]>>();
        var ids = new HashSet<string>();

        var orderedItems = manifest.GetProperty("items").EnumerateArray()
            .OrderBy(item => item.GetProperty("id").GetString(), StringComparer.Ordinal);

        foreach (var item in orderedItems)
        {
            string id = Required(item, "id");
            string genre = Required(item, "genre");
            if (!genres.Contains(genre))
                continue;

            if (!ids.Add(id))
                throw new InvalidDataException("Invalid private poster item.");

            byte[] jpeg = ReadVerifiedImage(root, item, id);

            if (!groups.TryGetValue(genre, out var group))
            {
                group = new List<byte[]>();
                groups.Add(genre, group);
            }

            group.Add(jpeg);
        }

        if (!genres.SetEquals(groups.Keys) || groups.Values.Any(group => group.Count < 5))
            throw new InvalidDataException("Private poster pack has insufficient genre coverage.");

        images = groups.ToDictionary(group => group.Key, group => group.Value.ToArray());
    }

    private static byte[] ReadVerifiedImage(string root, JsonElement item, string id)
    {
        string relative = Required(item, "relative_path");

        bool validName =
            id.All(character => char.IsAsciiLetterOrDigit(character) || character == '-') &&
            relative == "images/" + id + ".jpg";

        bool correctDimensions = item.GetProperty("width").GetInt32() == 800 &&
            item.GetProperty("height").GetInt32() == 450;

        bool heldSource =
            Required(item, "clip_id").StartsWith("cinema-", StringComparison.Ordinal) &&
            Required(item, "state") == "editorial-and-rights-hold" &&
            !item.GetProperty("active_pool").GetBoolean() &&
            !item.GetProperty("safe_pool_eligible").GetBoolean();

        if (!validName || !correctDimensions || !heldSource)
            throw new InvalidDataException("Invalid private poster item.");

        byte[] jpeg = File.ReadAllBytes(Path.Combine(root, "images", id + ".jpg"));
        if (jpeg.Length < 100 || jpeg.Length > 2_000_000 || jpeg[0] != 0xff || jpeg[1] != 0xd8)
            throw new InvalidDataException("Poster image verification failed.");

        string hash = Convert.ToHexStringLower(SHA256.HashData(jpeg));
        if (!hash.Equals(Required(item, "sha256"), StringComparison.Ordinal))
            throw new InvalidDataException("Poster image verification failed.");

        return jpeg;
    }

    private static string Required(JsonElement item, string key)
    {
        return item.GetProperty(key).GetString() ?? throw new InvalidDataException("Missing poster field: " + key);
    }

    public byte[] Find(string version, Coordinates coordinates, string genre)
    {
        var group = images[genre];

        var ordinal = (coordinates.Index - 1) / 9;

        var deck = Enumerable.Range(0, group.Length)
            .OrderBy(index => CatalogueRandom.Key(version, coordinates.Locale, coordinates.Seed,
                0, "rag-poster-v2:" + genre, index.ToString()))
            .ThenBy(index => index)
            .ToArray();

        int position = deck[(int)(ordinal % group.Length)];

        return group[position];
    }
}

