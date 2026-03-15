using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Media;
using BookLibrary.Models;

namespace BookLibrary.Services
{
    /// <summary>
    /// Owns all <see cref="AppTheme"/> definitions and knows how to apply
    /// a theme to a WPF <see cref="ResourceDictionary"/>.
    /// This is the only place that touches ResourceDictionary — Views and
    /// ViewModels never do.
    /// </summary>
    public class ThemeService
    {
        public static readonly IReadOnlyList<AppTheme> AllThemes = new List<AppTheme>
        {
            new("Indigo",   "#6366F1","#4F46E5","#F8FAFC","#FFFFFF","#E2E8F0","#0F172A","#64748B","#F1F5F9"),
            new("Violet",   "#8B5CF6","#7C3AED","#F8FAFC","#FFFFFF","#E2E8F0","#0F172A","#64748B","#F1F5F9"),
            new("Rose",     "#F43F5E","#E11D48","#FFF1F2","#FFFFFF","#FFE4E6","#1A0A0C","#9F1239","#FFF1F2"),
            new("Emerald",  "#10B981","#059669","#F0FDF4","#FFFFFF","#D1FAE5","#022C22","#065F46","#ECFDF5"),
            new("Amber",    "#F59E0B","#D97706","#FFFBEB","#FFFFFF","#FEF3C7","#1A1200","#92400E","#FEF9EE"),
            new("Sky",      "#0EA5E9","#0284C7","#F0F9FF","#FFFFFF","#BAE6FD","#082F49","#0369A1","#E0F2FE"),
            new("Slate",    "#475569","#334155","#F8FAFC","#FFFFFF","#E2E8F0","#0F172A","#64748B","#F1F5F9"),
            new("Midnight", "#818CF8","#6366F1","#0F172A","#1E293B","#334155","#F1F5F9","#94A3B8","#1E293B"),
            new("Forest",   "#22C55E","#16A34A","#0F1F0F","#122012","#1E3A1E","#F0FDF4","#86EFAC","#162816"),
            new("Crimson",  "#EF4444","#DC2626","#1A0505","#2A0808","#3F1010","#FEF2F2","#FCA5A5","#220707"),
        };

        private AppTheme _current = AllThemes[0];

        public AppTheme Current => _current;

        /// <summary>
        /// Applies <paramref name="theme"/> to the supplied resource dictionary
        /// and stores it as the new current theme.
        /// </summary>
        public void Apply(AppTheme theme, ResourceDictionary resources)
        {
            _current = theme;

            resources["AccentBrush"] = Brush(theme.Accent);
            resources["AccentHoverBrush"] = Brush(theme.AccentHover);
            resources["BgBrush"] = Brush(theme.Bg);
            resources["SurfaceBrush"] = Brush(theme.Surface);
            resources["CardBg"] = Brush(theme.Surface);   // alias for Surface
            resources["BorderBrush2"] = Brush(theme.Border);
            resources["TextPrimary"] = Brush(theme.TextPrimary);
            resources["TextSecondary"] = Brush(theme.TextSecondary);
            resources["SubtleBg"] = Brush(theme.SubtleBg);
            resources["SidebarBg"] = Brush(theme.SubtleBg);  // alias for SubtleBg
        }

        // ─── Helpers ──────────────────────────────────────────────────────────

        public static SolidColorBrush Brush(string hex) =>
            new((Color)ColorConverter.ConvertFromString(hex));

        public static Color ToColor(string hex) =>
            (Color)ColorConverter.ConvertFromString(hex);
    }
}