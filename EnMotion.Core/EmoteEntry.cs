namespace EnMotion.Core;

public sealed record EmoteEntry(
    uint Id,
    string Name,
    uint IconId,
    string TextCommand,
    IReadOnlyList<string> AnimationKeys,
    uint CategoryRow)
{
    // EmoteCategory: 1 General, 2 Special, 3 Expressions.
    public const uint ExpressionCategoryRow = 3;

    // Tänze haben keine eigene Kategorie, eindeutig ist nur der Animationspfad.
    private bool IsDance => AnimationKeys.Any(k => k.StartsWith("emote/dance", StringComparison.Ordinal));

    public EmoteKind Kind =>
        IsDance ? EmoteKind.Dance
        : CategoryRow == ExpressionCategoryRow ? EmoteKind.Expression
        : EmoteKind.Emote;
}

public enum EmoteKind { Emote, Dance, Expression }
