using System.Text.RegularExpressions;

public static class CanonPolicy
{
    private static readonly Regex Placeholder = new(@"{([a-z][a-z0-9-]*)\.([a-zA-Z][a-zA-Z0-9]*)}", RegexOptions.Compiled);
    private static readonly string[] Voices = ["enthusiast", "craft", "skeptic"];

    public static Scene[] Assemble(Family family, Variant variant)
    {
        var scenes = family.CommonScenes
            .Concat(variant.Scenes)
            .OrderBy(scene => scene.Order)
            .ToArray();

        Unique(scenes.Select(scene => scene.Id), "scene");
        Unique(scenes.Select(scene => scene.Order), "scene order");
        Unique(scenes.SelectMany(scene => scene.Facts).Select(fact => fact.Id), "fact");

        Require(scenes.Length >= 4 && scenes[0].Role == "setup" && scenes[^1].Role == "ending",
            "Canon must start at setup and end with an ending.");

        bool completeRoles =
            scenes.Count(scene => scene.Role == "ending") == 1 &&
            scenes.Count(scene => scene.Role == "setup") == 1 &&
            scenes.Count(scene => scene.Role == "conflict") == 1 &&
            scenes.Any(scene => scene.Role == "escalation");

        Require(completeRoles, "Incomplete canon roles.");

        var known = new HashSet<string>();
        for (int i = 0; i < scenes.Length; i++)
        {
            var scene = scenes[i];

            Require(scene.Order == i + 1, "Scene sequence must be contiguous.");
            Require(scene.Role is "setup" or "conflict" or "escalation" or "ending", "Unknown scene role.");

            bool followsPredecessor;
            if (i == 0)
            {
                followsPredecessor = scene.DependsOn.Length == 0;
            }
            else
            {
                followsPredecessor = scene.DependsOn.Length > 0 &&
                    scene.DependsOn.All(known.Contains) &&
                    scene.DependsOn.Contains(scenes[i - 1].Id);
            }

            Require(followsPredecessor, "Scene must follow its causal predecessor.");
            Require(scene.Facts.Length > 0, "Scene has no facts.");

            foreach (var fact in scene.Facts)
            {
                Require(fact.Visibility is "teaser" or "review" or "private", "Unknown fact visibility.");
                Require(!string.IsNullOrWhiteSpace(fact.Canon), "Empty canonical fact.");
                Require(fact.Slots.Values.All(value => !string.IsNullOrWhiteSpace(value)), "Empty slot.");

                if (scene.Role == "ending")
                    Require(fact.Visibility == "private", "Ending facts are private.");

                if (fact.Visibility == "private")
                {
                    Require(fact.LeakMarkers.Length > 0 && fact.LeakMarkers.All(value => value.Length >= 4),
                        "Private facts require nontrivial literal markers.");
                }
            }

            known.Add(scene.Id);
        }

        return scenes;
    }

    public static IEnumerable<Copy> Candidates(Family family, Variant variant, string kind)
    {
        return family.Copy.Where(copy =>
            copy.Kind == kind && (copy.Variants.Length == 0 || copy.Variants.Contains(variant.Id)));
    }

    public static string Render(Family family, Scene[] scenes, Variant variant, Copy copy)
    {
        Require(copy.Kind is "title" or "synopsis" or "review", "Unknown text kind.");
        Require(copy.Variants.Length == 0 || copy.Variants.Contains(variant.Id), "Incompatible variant.");
        Require(copy.FactIds.Length > 0 && copy.SceneIds.Length > 0, "Text must cite facts and scenes.");

        Unique(copy.FactIds, "citation");
        Unique(copy.SceneIds, "scene citation");

        var factMap = scenes
            .SelectMany(scene => scene.Facts.Select(fact => (Fact: fact, Scene: scene)))
            .ToDictionary(item => item.Fact.Id);

        Require(copy.FactIds.All(factMap.ContainsKey), "Copy references an absent fact.");
        Require(copy.SceneIds.All(id => scenes.Any(scene => scene.Id == id)), "Copy references an absent scene.");

        var citations = copy.FactIds.Select(id => factMap[id]).ToArray();
        var citedSceneIds = citations.Select(item => item.Scene.Id).ToHashSet();
        Require(citedSceneIds.SetEquals(copy.SceneIds), "Scene citations do not match fact citations.");

        Require(citations.All(item => item.Fact.Visibility == "teaser" ||
            copy.Kind == "review" && item.Fact.Visibility == "review"), "Fact not visible in this text kind.");

        if (copy.Kind == "title")
        {
            var motif = family.Motifs.SingleOrDefault(candidate => candidate.Id == copy.MotifId);
            Require(motif is not null && copy.FactIds.Contains(motif.FactId) &&
                factMap[motif.FactId].Fact.Visibility == "teaser", "Title must cite an active public motif.");
        }
        else
        {
            Require(copy.MotifId is null, "Only title copy has motif.");
        }

        if (copy.Kind == "review")
        {
            bool viewedScene = citations.Any(item =>
                item.Scene.Role == "escalation" && item.Fact.Visibility == "review");
            Require(Voices.Contains(copy.Voice) && viewedScene, "Review must use a voice and viewed-scene detail.");
        }
        else
        {
            Require(copy.Voice is null, "Only review copy has reviewer voice.");
        }

        string rendered = Placeholder.Replace(copy.Text, match =>
        {
            string factId = match.Groups[1].Value;
            string slot = match.Groups[2].Value;

            Require(copy.FactIds.Contains(factId), "Placeholder fact not explicitly cited.");
            Require(factMap.ContainsKey(factId), "Placeholder fact absent.");

            if (!factMap[factId].Fact.Slots.TryGetValue(slot, out var value))
                throw new InvalidDataException("Unknown placeholder slot.");

            return value;
        });

        Require(!string.IsNullOrWhiteSpace(rendered) && !rendered.Contains('{') && !rendered.Contains('}'),
            "Unresolved placeholder or blank copy.");

        var privateMarkers = family.CommonScenes
            .Concat(family.Variants.SelectMany(branch => branch.Scenes))
            .SelectMany(scene => scene.Facts)
            .Where(fact => fact.Visibility == "private")
            .SelectMany(fact => fact.LeakMarkers);

        foreach (string marker in privateMarkers)
            Require(!rendered.Contains(marker, StringComparison.OrdinalIgnoreCase), "Literal ending marker exposed.");

        return char.ToUpperInvariant(rendered[0]) + rendered[1..];
    }

    public static void Validate(Catalogue data)
    {
        Unique(data.Locales.Select(locale => locale.Locale), "locale");

        foreach (var region in data.Locales)
        {
            Unique(region.Names, "name");
            Unique(region.Families.Select(family => family.Id), "family");
            Require(region.Names.Length >= 6 && region.Families.Length >= 2, "Insufficient people or families.");

            foreach (var family in region.Families)
                ValidateFamily(region.Locale, family);
        }
    }

    private static void ValidateFamily(string locale, Family family)
    {
        Unique(family.Variants.Select(variant => variant.Id), "variant");
        Unique(family.Motifs.Select(motif => motif.Id), "motif");
        Unique(family.Copy.Select(copy => copy.Id), "copy");
        Require(family.Variants.Length >= 1, "At least one coherent variant is needed.");

        var allFacts = family.CommonScenes
            .Concat(family.Variants.SelectMany(branch => branch.Scenes))
            .SelectMany(scene => scene.Facts);

        Require(family.Motifs.All(motif => allFacts.Any(fact => fact.Id == motif.FactId)), "Motif fact absent.");

        foreach (var copy in family.Copy)
        {
            Require(copy.Variants.All(id => family.Variants.Any(variant => variant.Id == id)), "Unknown target variant.");
            Require(copy.Kind is "title" or "synopsis" or "review", "Unknown text kind.");
        }

        foreach (var variant in family.Variants)
        {
            try
            {
                ValidateVariant(family, variant);
            }
            catch (InvalidDataException error)
            {
                throw new InvalidDataException($"{locale}/{family.Id}/{variant.Id}: {error.Message}", error);
            }
        }
    }

    private static void ValidateVariant(Family family, Variant variant)
    {
        var scenes = Assemble(family, variant);

        foreach (var copy in family.Copy.Where(copy =>
            copy.Variants.Length == 0 || copy.Variants.Contains(variant.Id)))
        {
            _ = Render(family, scenes, variant, copy);
        }

        foreach (string kind in new[] { "title", "synopsis", "review" })
        {
            var copies = Candidates(family, variant, kind).ToArray();
            var texts = copies.Select(copy => Render(family, scenes, variant, copy)).ToArray();

            Unique(texts, "rendered text");

            bool enoughCopy;
            if (kind == "review")
                enoughCopy = texts.Length >= 10 && Voices.All(voice => copies.Any(copy => copy.Voice == voice));
            else
                enoughCopy = copies.Length >= 2;

            Require(enoughCopy, "Insufficient diverse copy for variant.");
        }
    }

    private static void Unique<T>(IEnumerable<T> values, string name)
    {
        var list = values.ToArray();
        Require(list.Distinct().Count() == list.Length, $"Duplicate {name}.");
    }

    private static void Require(bool ok, string error)
    {
        if (!ok)
            throw new InvalidDataException(error);
    }
}

