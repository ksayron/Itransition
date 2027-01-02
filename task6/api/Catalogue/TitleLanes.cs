using System.Numerics;
using System.Text;
using System.Text.RegularExpressions;

public sealed class TitleLanes
{
    public const int MinimumTitles = 20;

    private readonly Dictionary<(string Locale, string Family), TitleChoice[]> lanes = new();
    private static readonly Regex Whitespace = new(@"\s+", RegexOptions.Compiled);

    private sealed record TitleChoice(string Id, string Text);

    public static string Normalize(string title)
    {
        string normalized = title.Normalize(NormalizationForm.FormKC).Trim();

        return Whitespace.Replace(normalized, " ").ToUpperInvariant();
    }

    public TitleLanes(Catalogue data)
    {
        foreach (var region in data.Locales)
        {
            var groups = region.Families.GroupBy(family => family.Genre).ToArray();

            if (groups.Length != 9 || groups.Any(group => group.Count() != 5))
            {
                throw new InvalidDataException($"{region.Locale}: invalid genre/family counts for title allocation strategy.");
            }

            var owners = new Dictionary<string, (string Family, string Copy)>(StringComparer.Ordinal);

            foreach (var group in groups)
            {
                foreach (var family in group)
                {
                    var choices = BuildLane(region.Locale, family, owners);
                    lanes[(region.Locale, family.Id)] = choices;
                }
            }
        }
    }

    private static TitleChoice[] BuildLane(string locale, Family family,
        Dictionary<string, (string Family, string Copy)> owners)
    {
        var choices = new List<TitleChoice>();

        foreach (var copy in family.Copy.Where(copy => copy.Kind == "title" && copy.Variants.Length == 0))
        {
            var titles = family.Variants
                .Select(variant => CanonPolicy.Render(family, CanonPolicy.Assemble(family, variant), variant, copy))
                .Distinct(StringComparer.Ordinal)
                .ToArray();

            if (titles.Length != 1)
                continue;

            string title = titles[0];
            string normalized = Normalize(title);

            if (owners.TryGetValue(normalized, out var owner))
            {
                throw new InvalidDataException(
                    $"{locale}: duplicate lane title '{title}' in {owner.Family}/{owner.Copy} and {family.Id}/{copy.Id}.");
            }

            owners[normalized] = (family.Id, copy.Id);
            choices.Add(new TitleChoice(copy.Id, title));
        }

        if (choices.Count < MinimumTitles)
        {
            throw new InvalidDataException(
                $"{locale}/{family.Id}: only {choices.Count} branch-invariant public titles; need {MinimumTitles}.");
        }

        return choices.ToArray();
    }

    public string Choose(string version, string locale, string family, ulong seed, BigInteger occurrence)
    {
        var choices = lanes[(locale, family)];
        var ranked = choices
            .OrderBy(title => CatalogueRandom.Key(version, locale, seed, BigInteger.Zero, "title-lane:" + family, title.Id))
            .ThenBy(title => title.Id, StringComparer.Ordinal)
            .ToArray();

        return ranked[(int)(occurrence % ranked.Length)].Text;
    }
}

