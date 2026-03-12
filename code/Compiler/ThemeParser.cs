using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
#if !CLI
using Sandbox;
#endif


namespace Tailbox.Compiler
{
    /// <summary>
    /// Static parser for extracting configuration constants, color definitions, and themes
    /// from the global SCSS preflight file.
    /// </summary>
    /// <remarks>
    /// Architecture:
    /// - Operates purely during the initial compilation phase (one-time cost per recompile).
    /// - Discovers explicit custom themes based on CSS comments (e.g., <c>/* @Tailbox-default-mode: dark */</c>).
    /// - Identifies theme structures by parsing CSS block selectors (<c>:root</c>, <c>.dark</c>, <c>.theme-name.dark</c>).
    /// - Populates global configuration tokens (BorderRadius, FontFamily, BoxShadow) into the Tailbox defaults.
    ///
    /// Performance Notes:
    /// - Relies on precompiled regular expressions (<see cref="RegexOptions.Compiled"/>) for fast string scanning.
    /// - Since this runs during preflight analysis (and not per-frame/JIT), GC allocations from substring parsing 
    ///   are acceptable here as they simplify logic without harming reactive performance.
    /// </remarks>
    public static class ThemeParser
    {
        // ─── Precompiled Regex Patterns ─────────────────────────────────────────

        private static readonly Regex ModeDirectiveRegex = new(@"/\*\s*@Tailbox-default-mode:\s*(light|dark)\s*\*/", RegexOptions.IgnoreCase | RegexOptions.Compiled);
        private static readonly Regex ThemeDirectiveRegex = new(@"/\*\s*@Tailbox-default-theme:\s*([a-zA-Z0-9_\-]+)\s*\*/", RegexOptions.IgnoreCase | RegexOptions.Compiled);
        private static readonly Regex CommentStripRegex = new(@"/\*.*?\*/", RegexOptions.Singleline | RegexOptions.Compiled);
        private static readonly Regex BlockRegex = new(@"([^{}\s][^{}]*?)\s*\{([^}]+)\}", RegexOptions.Singleline | RegexOptions.Compiled);
        private static readonly Regex VarRegex = new(@"--([a-zA-Z0-9\-]+)\s*:\s*([^;]+);", RegexOptions.Compiled);
        private static readonly Regex AtRuleStripRegex = new(@"@[\w][\w\-]*[^{]*\{(?:[^{}]|\{[^{}]*\})*\}", RegexOptions.Singleline | RegexOptions.Compiled);

        // ─── Theme Metadata ─────────────────────────────────────────────────────

        /// <summary>
        /// Stores discovered theme colors.
        /// Key = theme name ("" for default), Value = Tuple containing Light and Dark dictionaries.
        /// Themes are auto-detected from SCSS blocks like <c>:root</c>, <c>.dark</c>, <c>.rose</c>, <c>.rose.dark</c>.
        /// </summary>
        internal static Dictionary<string, (Dictionary<string, string> Light, Dictionary<string, string> Dark)> ColorThemes { get; private set; } = new();

        /// <summary>
        /// List of all discovered custom color theme names (excluding the default empty string <c>""</c>).
        /// </summary>
        internal static List<string> AvailableThemes { get; private set; } = new();

        /// <summary>
        /// The currently active color theme name. An empty string (<c>""</c>) corresponds to the default root theme.
        /// </summary>
        public static string ActiveColorTheme { get; private set; } = "";

        // ─── Active Color Matrices ──────────────────────────────────────────────
        
        /// <summary>
        /// The active light-mode color mappings, after theme overrides have been applied.
        /// </summary>
        public static Dictionary<string, string> LightThemeColors { get; private set; } = new();

        /// <summary>
        /// The active dark-mode color mappings, after theme overrides have been applied.
        /// </summary>
        public static Dictionary<string, string> DarkThemeColors { get; private set; } = new();

        /// <summary>
        /// Refers to either <see cref="LightThemeColors"/> or <see cref="DarkThemeColors"/> depending on 
        /// the compiler's current execution pass (Light vs. Dark generation).
        /// </summary>
        public static Dictionary<string, string> CurrentColors { get; set; } = null;

        // ─── Parsing & Discovery ────────────────────────────────────────────────

        /// <summary>
        /// Parses raw SCSS content to extract theme behaviors, structural tokens, and color palettes.
        /// This creates the global blueprint logic for the JIT compiler.
        /// </summary>
        /// <param name="cssContent">The contents of globals.scss or shadcn-globals.scss.</param>
        public static void ParseAndInject(string cssContent)
        {
            if (string.IsNullOrWhiteSpace(cssContent)) return;

            // 1. Auto-discover Default Configuration from Comments
            var modeMatch = ModeDirectiveRegex.Match(cssContent);
            string mode = modeMatch.Success ? modeMatch.Groups[1].Value.ToLowerInvariant() : "dark";

            var themeMatch = ThemeDirectiveRegex.Match(cssContent);
            string theme = themeMatch.Success ? themeMatch.Groups[1].Value.Trim() : "";

#if !CLI
            TailboxRuntime.UpdateDefaultsFromScss(mode, theme);
#endif


            // 2. Discover Selector Blocks and Palettes
            ColorThemes.Clear();
            AvailableThemes.Clear();

            // Strip CSS comments to prevent false block parsing
            string cssNoComments = CommentStripRegex.Replace(cssContent, "");

            foreach (Match block in BlockRegex.Matches(cssNoComments))
            {
                string rawSelector = block.Groups[1].Value.Trim();
                string blockContent = block.Groups[2].Value;

                string themeName;
                bool isDark;

                // Classify the selector targeting
                if (rawSelector == ":root")
                {
                    themeName = "";
                    isDark = false;
                }
                else if (rawSelector == ".dark")
                {
                    themeName = "";
                    isDark = true;
                }
                else if (rawSelector.EndsWith(".dark", StringComparison.OrdinalIgnoreCase))
                {
                    // Custom theme dark mode -> e.g. ".amber-minimal.dark" 
                    themeName = rawSelector.Substring(1, rawSelector.Length - 6);
                    isDark = true;
                }
                else if (rawSelector.StartsWith(".", StringComparison.Ordinal))
                {
                    // Custom theme light mode -> e.g. ".amber-minimal"
                    themeName = rawSelector.Substring(1);
                    isDark = false;
                }
                else
                {
                    continue; // Unrecognized selector wrapper
                }

                if (!ColorThemes.ContainsKey(themeName))
                {
                    ColorThemes[themeName] = (new Dictionary<string, string>(), new Dictionary<string, string>());
                }

                var entry = ColorThemes[themeName];
                var target = isDark ? entry.Dark : entry.Light;

                ExtractColorVariables(blockContent, target);

                if (!string.IsNullOrEmpty(themeName) && !AvailableThemes.Contains(themeName))
                {
                    AvailableThemes.Add(themeName);
                }
            }

            // Immediately construct active themes
            ApplyActiveTheme();

            // 3. Extract Structural Variables (Radius, Fonts, Shadows)
            // Strip @-rules (like @media or @keyframes) to avoid variable confusion
            string stripped = AtRuleStripRegex.Replace(cssNoComments, "");
            var seen = new HashSet<string>(StringComparer.Ordinal);

            foreach (Match m in VarRegex.Matches(stripped))
            {
                string name = m.Groups[1].Value.Trim();
                string val  = m.Groups[2].Value.Trim();

                if (name.StartsWith("radius-", StringComparison.Ordinal) && seen.Add(name))
                {
                    DefaultTheme.BorderRadius[name.Substring(7)] = val;
                }
                else if (name == "radius" && seen.Add(name))
                {
                    DefaultTheme.BorderRadius["DEFAULT"] = val;
                }
                else if (name.StartsWith("font-", StringComparison.Ordinal) && seen.Add(name))
                {
                    string fontName  = name.Substring(5);
                    string firstFont = val.Split(',')[0].Trim().Trim('\'', '"', ' ');
                    DefaultTheme.FontFamily[fontName] = firstFont;
                }
                else if (name.StartsWith("shadow-", StringComparison.Ordinal) && seen.Add(name))
                {
                    string shadowName = name.Substring(7);
                    DefaultTheme.BoxShadow[shadowName] = val;
                }
                else if (name == "shadow" && seen.Add(name))
                {
                    DefaultTheme.BoxShadow["DEFAULT"] = val;
                }
            }
        }

        // ─── Theme Activation ───────────────────────────────────────────────────

        /// <summary>
        /// Updates the internal matrices for Light/Dark color sets.
        /// Invoked by <c>TailboxRuntime.SetColorTheme()</c>, which then performs a full CSS re-render.
        /// </summary>
        public static void SetColorTheme(string themeName)
        {
            ActiveColorTheme = themeName ?? "";
            ApplyActiveTheme();
        }

        /// <summary>
        /// Commits the active theme selection into the <see cref="LightThemeColors"/> and <see cref="DarkThemeColors"/> objects.
        /// Custom themes act as an overlay on top of the default root theme definitions.
        /// </summary>
        private static void ApplyActiveTheme()
        {
            var defaultLight = ColorThemes.ContainsKey("") ? ColorThemes[""].Light : null;
            var defaultDark  = ColorThemes.ContainsKey("") ? ColorThemes[""].Dark  : null;

            LightThemeColors.Clear();
            DarkThemeColors.Clear();

            // Establish baseline from ':root' and '.dark'
            if (defaultLight != null)
                foreach (var kvp in defaultLight) LightThemeColors[kvp.Key] = kvp.Value;
            
            if (defaultDark != null)
                foreach (var kvp in defaultDark) DarkThemeColors[kvp.Key] = kvp.Value;

            // Apply selected theme overlay overrides
            if (!string.IsNullOrEmpty(ActiveColorTheme) && ColorThemes.ContainsKey(ActiveColorTheme))
            {
                var customEntry = ColorThemes[ActiveColorTheme];
                
                foreach (var kvp in customEntry.Light)
                    LightThemeColors[kvp.Key] = kvp.Value;
                    
                foreach (var kvp in customEntry.Dark)
                    DarkThemeColors[kvp.Key] = kvp.Value;
            }
        }

        /// <summary>
        /// Extracts CSS color format variables and attaches them to the assigned target matrix.
        /// Explicitly filters out structural tokens ensuring colors stay independent.
        /// </summary>
        private static void ExtractColorVariables(string blockContent, Dictionary<string, string> target)
        {
            foreach (Match m in VarRegex.Matches(blockContent))
            {
                string name = m.Groups[1].Value.Trim();
                string val  = m.Groups[2].Value.Trim();
                
                if (!name.StartsWith("shadow", StringComparison.Ordinal) && 
                    !name.StartsWith("radius", StringComparison.Ordinal) && 
                    !name.StartsWith("font", StringComparison.Ordinal) && 
                    !name.StartsWith("tracking", StringComparison.Ordinal) && 
                    !name.StartsWith("spacing", StringComparison.Ordinal))
                {
                    target[name] = val;
                }
            }
        }

        /// <summary>
        /// Pushes an active color matrix into the primary generation dictionaries used by the compiler plugins.
        /// </summary>
        internal static void ApplyColorsToTheme(Dictionary<string, string> colors)
        {
            foreach (var kvp in colors)
            {
                DefaultColors.All[kvp.Key] = kvp.Value;
                DefaultColors.Base[kvp.Key] = kvp.Value;
                DefaultTheme.Colors[kvp.Key] = kvp.Value;
                DefaultTheme.BorderColor[kvp.Key] = kvp.Value;
            }
        }
    }
}

