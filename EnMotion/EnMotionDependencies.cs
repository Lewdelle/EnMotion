namespace EnMotion;

public static class EnMotionDependencies
{
    public static readonly IReadOnlyList<DependencyGroup> Groups =
    [
        new(new("Required", "Erforderlich"), DependencyKind.Required,
        [
            // Penumbra liegt nicht in Dalamuds Haupt-Repository.
            new("Penumbra", "Penumbra", new("Detects which emotes your mods change.", "Erkennt, welche Emotes deine Mods verändern."), "https://github.com/xivdev/Penumbra",
                ["https://raw.githubusercontent.com/Ottermandias/SeaOfStars/main/repo.json"]),
        ]),
    ];
}
