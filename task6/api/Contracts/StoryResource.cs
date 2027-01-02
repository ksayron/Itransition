public sealed record Catalogue(string Version, LocaleResource[] Locales);

public sealed record LocaleResource(string Locale, string[] Names, Family[] Families);

public sealed record Family(
    string Id,
    string Genre,
    Scene[] CommonScenes,
    Variant[] Variants,
    Motif[] Motifs,
    Copy[] Copy);

public sealed record Variant(string Id, Scene[] Scenes);

public sealed record Scene(string Id, int Order, string Role, string[] DependsOn, Fact[] Facts);

public sealed record Fact(
    string Id,
    string Visibility,
    string Canon,
    Dictionary<string, string> Slots,
    string[] LeakMarkers);

public sealed record Motif(string Id, string FactId);

public sealed record Copy(
    string Id,
    string Kind,
    string[] Variants,
    string Text,
    string[] FactIds,
    string[] SceneIds,
    string? MotifId,
    string? Voice);

