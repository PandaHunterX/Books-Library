using System.Text.RegularExpressions;

namespace BookLibrary.Services
{
    /// <summary>
    /// Strips Markdown and OpenLibrary-specific boilerplate from description strings.
    ///
    /// OpenLibrary descriptions contain:
    ///   - Inline links:      [label](url)
    ///   - Reference links:   [label][1]  or  [source][2]
    ///   - Reference defs:    [1]: https://...
    ///   - "Contains:" blocks listing internal links
    ///   - "Preceded/Followed by:" navigation lines
    ///   - Horizontal rules:  ----
    ///   - Bold/italic markdown
    ///   - Headings
    /// </summary>
    public static class MarkdownStripper
    {
        public static string Strip(string? raw)
        {
            if (string.IsNullOrWhiteSpace(raw)) return "";

            var text = raw;

            // ── Images (must run before link stripping) ───────────────────────
            // ![alt](url) → remove entirely
            text = Regex.Replace(text, @"!\[[^\]]*\]\([^)]+\)", "");

            // ── Inline links: [label](url) → label ───────────────────────────
            text = Regex.Replace(text, @"\[([^\]]+)\]\([^)]+\)", "$1");

            // ── Reference-style links: [label][id] → label ───────────────────
            // Covers [source][2], [Harry Potter][1], etc.
            text = Regex.Replace(text, @"\[([^\]]+)\]\[[^\]]*\]", "$1");

            // ── Bare reference markers: [2] [source] alone on text → remove ──
            text = Regex.Replace(text, @"\[\d+\]", "");

            // ── Reference definitions: lines like [1]: https://... → remove ──
            text = Regex.Replace(text, @"^\s*\[\d+\]:\s*\S+.*$", "", RegexOptions.Multiline);

            // ── OpenLibrary boilerplate blocks ────────────────────────────────
            // "Contains:" section — everything from "Contains:" to next blank line
            text = Regex.Replace(text, @"Contains:.*?(\n\n|$)", "\n", RegexOptions.Singleline);

            // "Preceded by:" / "Followed by:" navigation lines
            text = Regex.Replace(text, @"^(Preceded|Followed)\s+by:.*$", "", RegexOptions.Multiline | RegexOptions.IgnoreCase);

            // "Source edition:" lines
            text = Regex.Replace(text, @"^Source edition:.*$", "", RegexOptions.Multiline | RegexOptions.IgnoreCase);

            // ── Bold / italic ─────────────────────────────────────────────────
            text = Regex.Replace(text, @"\*\*(.+?)\*\*|__(.+?)__", m =>
                m.Groups[1].Success ? m.Groups[1].Value : m.Groups[2].Value);
            text = Regex.Replace(text, @"\*(.+?)\*|_(.+?)_", m =>
                m.Groups[1].Success ? m.Groups[1].Value : m.Groups[2].Value);

            // ── Headings: ## Title → Title ────────────────────────────────────
            text = Regex.Replace(text, @"^#{1,6}\s+", "", RegexOptions.Multiline);

            // ── Horizontal rules ──────────────────────────────────────────────
            text = Regex.Replace(text, @"^[-*_]{2,}\s*$", "", RegexOptions.Multiline);

            // ── Bullet points ─────────────────────────────────────────────────
            text = Regex.Replace(text, @"^[*\-]\s+", "• ", RegexOptions.Multiline);

            // ── Leftover citation parentheticals: (source) (note) etc. ──────
            // After stripping [source][2] → "source", lines like "([source][2])"
            // become "(source)" — remove any line that is ONLY a parenthetical word
            text = Regex.Replace(text, @"^\s*\(\w+\)\s*$", "", RegexOptions.Multiline);

            // ── Trailing whitespace on each line ─────────────────────────────
            text = Regex.Replace(text, @"[ \t]+$", "", RegexOptions.Multiline);

            // ── Collapse 3+ blank lines → 2 ──────────────────────────────────
            text = Regex.Replace(text, @"\n{3,}", "\n\n");

            return text.Trim();
        }
    }
}