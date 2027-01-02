using System.Numerics;

internal sealed class FamilySelection
{
    private readonly string version;
    public FamilySelection(string version)
    {
        this.version = version;
    }

    public Family[] SelectFamilies(LocaleResource region, ulong seed, BigInteger page)
    {
        var groups = region.Families.GroupBy(family => family.Genre).ToArray();

        var orderedGroups = groups
            .OrderBy(group => CatalogueRandom.Key(version, region.Locale, seed, BigInteger.Zero, "deck-genre-order", group.Key))
            .ThenBy(group => group.Key, StringComparer.Ordinal)
            .Select(group => OrderFamilies(group, region.Locale, seed, "deck-family-order"))
            .ToArray();

        var deck = new List<Family>();
        for (int familyIndex = 0; familyIndex < orderedGroups[0].Length; familyIndex++)
        {
            foreach (var group in orderedGroups)
                deck.Add(group[familyIndex]);
        }

        BigInteger start = (page - 1) * MovieCatalogue.PageSize;
        var pageFamilies = new Family[MovieCatalogue.PageSize];

        for (int slot = 0; slot < MovieCatalogue.PageSize; slot++)
        {
            int position = (int)((start + slot) % deck.Count);
            pageFamilies[slot] = deck[position];
        }

        return pageFamilies;
    }

    private Family[] OrderFamilies(IEnumerable<Family> families, string locale, ulong seed, string domain)
    {
        return families
            .OrderBy(family => CatalogueRandom.Key(version, locale, seed, BigInteger.Zero, domain, family.Id))
            .ThenBy(family => family.Id, StringComparer.Ordinal)
            .ToArray();
    }

    public (Variant Variant, BigInteger Occurrence) SelectVariant(
        LocaleResource region, ulong seed, BigInteger index, Family family)
    {
        var variantOrder = family.Variants
            .OrderBy(variant => CatalogueRandom.Key(version, region.Locale, seed, BigInteger.Zero,
                "canon-variant-order:" + family.Id, variant.Id))
            .ThenBy(variant => variant.Id, StringComparer.Ordinal)
            .ToArray();

        BigInteger occurrence = (index - 1) / region.Families.Length;

        var variant = variantOrder[(int)(occurrence % variantOrder.Length)];

        return (variant, occurrence);
    }
}

