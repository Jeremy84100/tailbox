using System;
using System.Collections.Generic;
using Sandbox;

namespace Tailbox.Compiler
{
    /// <summary>
    /// The central orchestration hub for the Tailbox CSS system. 
    /// Manages theme state, file-system scanning, and the Just-In-Time (JIT) compilation loop.
    /// </summary>
    /// <remarks>
    /// Architecture:
    /// - <see cref="TailboxRuntime"/> acts as a singleton-style facade for the compilation pipeline.
    /// - It coordinates between <see cref="TailboxEngine"/> (the generator) and s&box's <see cref="Sandbox.UI.StyleSheet"/>.
    /// - Implements a "Dirty JIT" pattern: runtime modifications are staged and then committed to native code via <see cref="CommitJIT"/>.
    /// </remarks>
    public static class TailboxRuntime
    {
        // ─── Fields & State ─────────────────────────────────────────────────────

        private static string _globalCssString = null;
        private static System.Text.StringBuilder _globalCssBuilder = null;
        private static HashSet<string> _nonTailboxClassesCache = new(StringComparer.OrdinalIgnoreCase);
        
        internal static bool _isJITDirty = false;
        
        /// <summary>
        /// A monotonic version number incremented whenever the global stylesheet changes.
        /// Reactive components (TailboxPanels) subscribe to this to trigger re-scans.
        /// </summary>
        public static int TranslationVersion = 0;

        private static Sandbox.UI.StyleSheet _parsedStyleSheet = null;

        /// <summary>
        /// The native s&box stylesheet converted from Tailbox CSS.
        /// Accessing this property triggers an lazy initial compilation if necessary.
        /// </summary>
        public static Sandbox.UI.StyleSheet ParsedStyleSheet 
        { 
            get
            {
                if (_globalCssString == null) Compile();
                return _parsedStyleSheet;
            }
            private set => _parsedStyleSheet = value;
        }
        
        /// <summary>
        /// Invoked after a successful CSS generation pass.
        /// </summary>
        public static Action OnCssGenerated;

        // ─── Theme Management ───────────────────────────────────────────────────

        private const string ThemeCookieKey = "Tailbox.theme";

        /// <summary>
        /// Dispatched when the UI theme switches (e.g., Light -> Dark).
        /// </summary>
        public static Action OnThemeChanged;

        private static string _currentTheme;

        /// <summary>
        /// The fallback theme used when no user preference is found in cookies.
        /// </summary>
        public static string DefaultTheme { get; set; } = "light";

        /// <summary>
        /// The currently active UI theme. Checks persistence (cookies) before falling back.
        /// </summary>
        public static string CurrentTheme
        {
            get
            {
                if (_currentTheme == null)
                {
                    string cookie = Game.Cookies.Get(ThemeCookieKey, "");
                    _currentTheme = string.IsNullOrEmpty(cookie) ? DefaultTheme : cookie;
                }
                return _currentTheme;
            }
            private set => _currentTheme = value;
        }

        /// <summary>
        /// Syncs theme defaults discovered from the SCSS preflight.
        /// </summary>
        internal static void UpdateDefaultsFromScss(string defaultMode, string defaultColorTheme)
        {
            DefaultTheme = string.IsNullOrEmpty(defaultMode) ? "dark" : defaultMode;
            DefaultColorTheme = defaultColorTheme ?? "";

            if (string.IsNullOrEmpty(Game.Cookies.Get(ThemeCookieKey, "")))
            {
                if (_currentTheme != DefaultTheme) 
                {
                    _currentTheme = DefaultTheme;
                    OnThemeChanged?.Invoke();
                }
            }
        }

        /// <summary>
        /// Updates the active theme and persists the choice to the user's cookies.
        /// </summary>
        /// <param name="theme">Expected: "dark" or "light".</param>
        public static void SetTheme(string theme)
        {
            if (string.IsNullOrEmpty(theme)) return;
            theme = theme.ToLowerInvariant();
            
            if (theme != "dark" && theme != "light") return;
            if (string.Equals(CurrentTheme, theme, StringComparison.Ordinal)) return;

            CurrentTheme = theme;
            Game.Cookies.Set(ThemeCookieKey, theme);
            OnThemeChanged?.Invoke();
        }

        /// <summary>
        /// Toggles between light and dark modes.
        /// </summary>
        public static void ToggleTheme() => SetTheme(CurrentTheme == "dark" ? "light" : "dark");

        // ─── Color Themes ───────────────────────────────────────────────────────

        private const string ColorThemeCookieKey = "Tailbox.color-theme";

        /// <summary>
        /// The default color-scheme applied if the user has not selected one.
        /// </summary>
        public static string DefaultColorTheme { get; set; } = "";

        /// <summary>
        /// All color themes discovered within the project's globals.scss.
        /// </summary>
        public static List<string> AvailableColorThemes => ThemeParser.AvailableThemes;

        /// <summary>
        /// The name of the currently active custom color theme.
        /// </summary>
        public static string ActiveColorTheme => ThemeParser.ActiveColorTheme;

        /// <summary>
        /// Switches the active color theme and performs a silent re-render of the stylesheet.
        /// </summary>
        public static void SetColorTheme(string themeName)
        {
            string normalized = themeName ?? "";
            if (string.Equals(ActiveColorTheme, normalized, StringComparison.Ordinal)) return;

            ThemeParser.SetColorTheme(normalized);
            Game.Cookies.Set(ColorThemeCookieKey, string.IsNullOrEmpty(normalized) ? "_default" : normalized);

            // Re-render using cached razor content to avoid expensive Disk I/O
            if (!string.IsNullOrEmpty(_cachedRazorContent))
            {
                _globalCssString = null;
                _globalCssBuilder = null;
                _isJITDirty = false;
                CompileFromContent(_cachedRazorContent);
            }
            else
            {
                Recompile();
            }
        }

        // ─── Compilation Pipeline ───────────────────────────────────────────────

        /// <summary>
        /// Maps raw Tailwind-style classes to their sanitized s&box CSS handles.
        /// </summary>
        public static Dictionary<string, string> RenamedClasses { get; private set; } = new();
        
        /// <summary>
        /// Maps sanitized handles back to raw classes for debug tracing.
        /// </summary>
        public static Dictionary<string, string> InverseRenamedClasses { get; private set; } = new();

        /// <summary>
        /// The final raw CSS string emitted by the compiler.
        /// </summary>
        public static string GlobalCss
        {
            get
            {
                if (_globalCssString == null) Compile();
                else if (_isJITDirty) _globalCssString = _globalCssBuilder?.ToString();
                return _globalCssString ?? "";
            }
        }

        private static string _cachedRazorContent = null;

        /// <summary>
        /// Performs a full project scan of .scss, .razor, and .cs files to build the initial stylesheet.
        /// </summary>
        public static void Compile()
        {
            // Discover and Parse System SCSS
            try
            {
                string scssFile = FindMainScss();
                if (scssFile != null)
                {
                    string themeGlobalCss = FileSystem.Mounted.ReadAllText(scssFile);
                    ThemeParser.ParseAndInject(themeGlobalCss);
                    InitializeColorTheme();
                }
            }
            catch (Exception ex) 
            { 
                 Log.Warning($"[Tailbox] Failed to parse SCSS preflight: {ex.Message}"); 
            }

            // Scan Project Razor Components
            try
            {
                var razorFiles = FileSystem.Mounted.FindFile("/", "*.razor", true);
                var csFiles = FileSystem.Mounted.FindFile("/", "*.cs", true);
                var stringBuilder = new System.Text.StringBuilder();

                foreach (var file in razorFiles)
                {
                    stringBuilder.Append(' ').Append(FileSystem.Mounted.ReadAllText(file));
                }
                
                foreach (var file in csFiles)
                {
                    string content = FileSystem.Mounted.ReadAllText(file);
                    if (content.Contains("AddClass"))
                        stringBuilder.Append(' ').Append(content);
                }
                
                _cachedRazorContent = stringBuilder.ToString();
                CompileFromContent(_cachedRazorContent);
            }
            catch (Exception ex)
            {
                Log.Warning($"[Tailbox] Critical failure scanning .razor hierarchy: {ex.Message}");
                _globalCssString = "/* Tailbox compilation error: Check logs */";
            }
        }

        private static string FindMainScss()
        {
            var files = FileSystem.Mounted.FindFile("/", "globals.scss", true);
            foreach (var f in files) return f;
            
            files = FileSystem.Mounted.FindFile("/", "shadcn-globals.scss", true);
            foreach (var f in files) return f;

            return null;
        }

        private static void InitializeColorTheme()
        {
            string rawCookie = Game.Cookies.Get(ColorThemeCookieKey, "");
            string apply;

            if (rawCookie == "_default") apply = "";
            else if (string.IsNullOrEmpty(rawCookie)) apply = DefaultColorTheme;
            else apply = rawCookie;

            if (!string.IsNullOrEmpty(apply) && !ThemeParser.AvailableThemes.Contains(apply)) apply = "";
            ThemeParser.SetColorTheme(apply);
        }

        private static void CompileFromContent(string fullRazorContent)
        {
            var candidates = Extractor.ExtractClasses(fullRazorContent);

            // Light Pass
            ThemeParser.CurrentColors = ThemeParser.LightThemeColors;
            ThemeParser.ApplyColorsToTheme(ThemeParser.LightThemeColors);
            _compileLight ??= new TailboxEngine();
            string lightCss = _compileLight.Compile(candidates, "");

            // Dark Pass (Overrides Only)
            ThemeParser.CurrentColors = ThemeParser.DarkThemeColors;
            ThemeParser.ApplyColorsToTheme(ThemeParser.DarkThemeColors);
            _compileDark ??= new TailboxEngine();
            string darkCss = _compileDark.CompileDarkOverrides(candidates, ".dark ", _compileLight.LastDeclarations);

            // Assembly
            var sb = new System.Text.StringBuilder(16384);
            sb.AppendLine("/* Tailbox Auto-Generated Stylesheet */");
            sb.AppendLine("/* Preflight */").AppendLine(Preflight.GetCss());
            sb.AppendLine("/* Light Theme */").AppendLine(lightCss);
            sb.AppendLine("/* Dark Theme */").AppendLine(darkCss);
            
            _globalCssBuilder = sb;
            _globalCssString = sb.ToString();

            try { ParsedStyleSheet = Sandbox.UI.StyleSheet.FromString(_globalCssString); } catch { }

            // Sync Map
            RenamedClasses = _compileLight.RenamedClasses;
            InverseRenamedClasses.Clear();
            foreach (var kvp in RenamedClasses) InverseRenamedClasses[kvp.Value] = kvp.Key;



            TranslationVersion++;
            OnCssGenerated?.Invoke();
        }

        // ─── JIT Loop & Helpers ─────────────────────────────────────────────────

        private static TailboxEngine _compileLight;
        private static TailboxEngine _compileDark;
        private static TailboxEngine _jitLightEngine;
        private static TailboxEngine _jitDarkEngine;

        /// <summary>
        /// Attempts to compile a single class encountered at runtime (e.g., dynamically set via code).
        /// </summary>
        /// <returns>True if the class was a valid Tailbox token and CSS was generated.</returns>
        public static bool TryJITCompile(string rawClass, out string sanitizedClass)
        {
            sanitizedClass = null;
            if (string.IsNullOrEmpty(rawClass)) return false;
            if (_nonTailboxClassesCache.Contains(rawClass)) return false;
            if (RenamedClasses.TryGetValue(rawClass, out sanitizedClass)) return true;
            if (InverseRenamedClasses.TryGetValue(rawClass, out _)) return false; 
            
            if (_jitLightEngine == null)
            {
                _jitLightEngine = new TailboxEngine();
                _jitDarkEngine = new TailboxEngine();
            }

            if (_globalCssBuilder == null) 
            {
                int capacity = (_globalCssString?.Length ?? 0) + 8192;
                _globalCssBuilder = new System.Text.StringBuilder(_globalCssString ?? "", capacity);
            }

            int initialLength = _globalCssBuilder.Length;
            _globalCssBuilder.Append('\n').Append("/* JIT: ").Append(rawClass).AppendLine(" */");

            ThemeParser.CurrentColors = ThemeParser.LightThemeColors;
            if (!_jitLightEngine.CompileSingleClass(rawClass, "", _globalCssBuilder))
            {
                _nonTailboxClassesCache.Add(rawClass);
                _globalCssBuilder.Length = initialLength;
                return false;
            }

            ThemeParser.CurrentColors = ThemeParser.DarkThemeColors;
            _jitDarkEngine.CompileSingleClass(rawClass, ".dark ", _globalCssBuilder);
            
            _isJITDirty = true;

            // Map Discovery
            if (_jitLightEngine.RenamedClasses.TryGetValue(rawClass, out string jitRenamed))
            {
                sanitizedClass = jitRenamed;
                RenamedClasses[rawClass] = sanitizedClass;
                InverseRenamedClasses[sanitizedClass] = rawClass;
            }
            else
            {
                sanitizedClass = rawClass;
                RenamedClasses[rawClass] = rawClass;
                InverseRenamedClasses[rawClass] = rawClass;
            }

            TranslationVersion++;
            return true;
        }

        /// <summary>
        /// Forces a complete re-scan and invalidation of all caches.
        /// Usually triggered by file hot-loading.
        /// </summary>
        [Event("hotloaded")]
        public static void Recompile()
        {
            _globalCssString = null;
            _globalCssBuilder = null;
            _nonTailboxClassesCache.Clear();
            _isJITDirty = false;
            Compile();
        }

        private static bool _commitRequested = false;

        /// <summary>
        /// Schedules a CommitJIT for the next frame. 
        /// Use this instead of CommitJIT directly to batch multiple changes.
        /// </summary>
        public static async void RequestCommit()
        {
            if (!_isJITDirty || _commitRequested) return;
            
            _commitRequested = true;
            await Sandbox.GameTask.Delay( 1 ); // Wait 1ms/frame to batch
            _commitRequested = false;
            
            CommitJIT();
        }

        /// <summary>
        /// Commits all JIT-staged CSS modifications to the native s&box engine.
        /// This is the final step to realize dynamic visual changes.
        /// </summary>
        public static void CommitJIT()
        {
            if (!_isJITDirty) return;
            
            try
            {
                _globalCssString = _globalCssBuilder?.ToString();
                ParsedStyleSheet = Sandbox.UI.StyleSheet.FromString(_globalCssString);
                TailboxPanel.ForceGlobalInject();
            }
            catch { }
            finally { _isJITDirty = false; }
        }
    }
}
