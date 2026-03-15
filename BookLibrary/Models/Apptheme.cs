namespace BookLibrary.Models
{
    /// <summary>
    /// Immutable descriptor for a full application colour theme.
    /// Consumed by <c>ThemeService</c> to update the WPF ResourceDictionary.
    /// Declared as a record so themes can be non-destructively modified
    /// (e.g. dark-mode overlay via <c>theme with { Bg = "…" }</c>).
    /// </summary>
    public record AppTheme(
        string Name,
        string Accent,
        string AccentHover,
        string Bg,
        string Surface,
        string Border,
        string TextPrimary,
        string TextSecondary,
        string SubtleBg);
}