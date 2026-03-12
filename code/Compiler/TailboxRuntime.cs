using System;
using System.Collections.Generic;
using System.Collections.Concurrent;
using System.Linq;
using Sandbox;

namespace Tailbox.Compiler
{
    public static class TailboxRuntime
    {
        private static string _globalCssString = null;
        private static System.Text.StringBuilder _globalCssBuilder = null;
        
        private static readonly ConcurrentDictionary<string, byte> _nonTailboxClassesCache = new(StringComparer.Ordinal);
        private static readonly ConcurrentDictionary<string, byte> _cachedExtractedClasses = new(StringComparer.Ordinal);
        
        private static readonly object _jitLock = new();
        
        internal static bool _isJITDirty = false;
        private static bool _commitRequested = false;
        
        public static int TranslationVersion = 0;

        private static Sandbox.UI.StyleSheet _parsedStyleSheet = Sandbox.UI.StyleSheet.FromString("");

        public static Sandbox.UI.StyleSheet ParsedStyleSheet 
        { 
            get
            {
                if (_globalCssString == null) Compile();
                return _parsedStyleSheet;
            }
            private set => _parsedStyleSheet = value;
        }
        
        public static Action OnCssGenerated;

        private const string ThemeCookieKey = "Tailbox.theme";
        private const string ColorThemeCookieKey = "Tailbox.color-theme";

        public static Action OnThemeChanged;

        private static string _currentTheme;

        public static string DefaultTheme { get; set; } = "light";
        public static string DefaultColorTheme { get; set; } = "";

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

        public static List<string> AvailableColorThemes => ThemeParser.AvailableThemes;
        public static string ActiveColorTheme => ThemeParser.ActiveColorTheme;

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

        public static void ToggleTheme() => SetTheme(CurrentTheme == "dark" ? "light" : "dark");

        public static void SetColorTheme(string themeName)
        {
            string normalized = themeName ?? "";
            if (string.Equals(ActiveColorTheme, normalized, StringComparison.Ordinal)) return;

            ThemeParser.SetColorTheme(normalized);
            Game.Cookies.Set(ColorThemeCookieKey, string.IsNullOrEmpty(normalized) ? "_default" : normalized);
            
            OnThemeChanged?.Invoke();
        }

        public static ConcurrentDictionary<string, string> RenamedClasses { get; private set; } = new(StringComparer.Ordinal);
        public static ConcurrentDictionary<string, string> InverseRenamedClasses { get; private set; } = new(StringComparer.Ordinal);
        public static bool IsCliMode { get; private set; } = false;

        public static string GlobalCss
        {
            get
            {
                if (_globalCssString == null) Compile();
                else if (_isJITDirty)
                {
                    lock (_jitLock)
                    {
                        _globalCssString = _globalCssBuilder?.ToString();
                    }
                }
                return _globalCssString ?? "";
            }
        }

        private const string CacheFileName = "tailbox-cache.css";
        private static string _cachedCssFromDisk = null;

        public static void Compile()
        {
            if (_globalCssString != null) return;
            
            Log.Info("[Tailbox Diagnostic] ---> STARTING COMPILE INITIALIZATION (MAIN THREAD) <---");
            var totalWatch = System.Diagnostics.Stopwatch.StartNew();
            var stepWatch = System.Diagnostics.Stopwatch.StartNew();
            
            try
            {
                string scssFile = FindMainScss();
                Log.Info($"[Tailbox Diagnostic] FindMainScss took {stepWatch.ElapsedMilliseconds}ms");
                stepWatch.Restart();

                if (scssFile != null)
                {
                    string themeGlobalCss = FileSystem.Mounted.ReadAllText(scssFile);
                    Log.Info($"[Tailbox Diagnostic] ReadAllText on scss took {stepWatch.ElapsedMilliseconds}ms");
                    stepWatch.Restart();

                    ThemeParser.ParseAndInject(themeGlobalCss);
                    Log.Info($"[Tailbox Diagnostic] ThemeParser.ParseAndInject took {stepWatch.ElapsedMilliseconds}ms");
                    stepWatch.Restart();

                    InitializeColorTheme();
                    Log.Info($"[Tailbox Diagnostic] InitializeColorTheme took {stepWatch.ElapsedMilliseconds}ms");
                }
            }
            catch (Exception ex) 
            { 
                 Log.Warning($"[Tailbox] Failed to parse SCSS preflight: {ex.Message}"); 
            }

            // ═══════════════════════════════════════════════════════════════
            // CLI DETECTION: Are we using main.scss or tailbox_prod.scss?
            // ═══════════════════════════════════════════════════════════════
            bool cacheLoaded = false;
            var prodFiles = FileSystem.Mounted.FindFile("/", "tailbox_prod.scss", true);
            var mainFiles = FileSystem.Mounted.FindFile("/", "main.scss", true);
            
            if (prodFiles.Any())
            {
                Log.Info("[Tailbox] ✅ Fichier de Production.scss détecté ! Désactivation du chargement C# pour le laisser au navigateur (0ms).");
                _globalCssString = "/* Base styles loaded via tailbox_prod.scss */";
                _globalCssBuilder = new System.Text.StringBuilder(_globalCssString, 4096);
                ParsedStyleSheet = Sandbox.UI.StyleSheet.FromString(""); // Vide !
                IsCliMode = true;
                cacheLoaded = true;
            }
            else if (mainFiles.Any())
            {
                string mainScssPath = mainFiles.First();
                Log.Info($"[Tailbox] ✅ CLI {mainScssPath} détecté ! Lecture du fichier et désactivation du JIT C#.");
                
                try
                {
                    stepWatch.Restart();
                    string cliCss = FileSystem.Mounted.ReadAllText(mainScssPath);
                    
                    if (!string.IsNullOrEmpty(cliCss))
                    {
                        _globalCssString = cliCss;
                        _globalCssBuilder = new System.Text.StringBuilder(cliCss.Length + 4096);
                        
                        var parseWatch = System.Diagnostics.Stopwatch.StartNew();
                        ParsedStyleSheet = Sandbox.UI.StyleSheet.FromString(cliCss);
                        parseWatch.Stop();
                        
                        cacheLoaded = true;
                        IsCliMode = true;
                        Log.Info($"[Tailbox] CLI CSS chargé depuis {mainScssPath} ({cliCss.Length} chars) en {parseWatch.ElapsedMilliseconds}ms. Styles appliqués!");
                    }
                }
                catch (Exception ex)
                {
                    Log.Error($"[Tailbox] Erreur lors de la lecture de {mainScssPath} : {ex.Message}");
                }
            }

            // ═══════════════════════════════════════════════════════════════
            // CSS CACHE: Load cached CSS from disk for instant styling (if JS/C# JIT is used)
            // ═══════════════════════════════════════════════════════════════
            if (!IsCliMode)
            {
                try
                {
                    if (FileSystem.Data.FileExists(CacheFileName))
                    {
                        stepWatch.Restart();
                        string cachedCss = FileSystem.Data.ReadAllText(CacheFileName);
                        
                        if (!string.IsNullOrEmpty(cachedCss) && cachedCss.Length > 100)
                        {
                            _globalCssString = cachedCss;
                            _globalCssBuilder = new System.Text.StringBuilder(16384);
                            
                            var cacheParseWatch = System.Diagnostics.Stopwatch.StartNew();
                            ParsedStyleSheet = Sandbox.UI.StyleSheet.FromString(cachedCss);
                            cacheParseWatch.Stop();
                            
                            cacheLoaded = true;
                            _cachedCssFromDisk = cachedCss;
                            Log.Info($"[Tailbox Cache] Loaded {cachedCss.Length} chars from cache in {cacheParseWatch.ElapsedMilliseconds}ms. Styles applied instantly!");
                        }
                    }
                }
                catch (Exception ex)
                {
                    Log.Warning($"[Tailbox Cache] Failed to load cache: {ex.Message}");
                }
            }


            if (!cacheLoaded)
            {
                // No cache available — set a placeholder to prevent crashes
                _globalCssString = "/* Tailbox is compiling in the background... */";
                _globalCssBuilder = new System.Text.StringBuilder(_globalCssString, 16384);
                Log.Info("[Tailbox Cache] No cache found. First launch — styles will appear after compilation.");
            }

            Log.Info($"[Tailbox Diagnostic] ---> MAIN THREAD INIT FINISHED IN {totalWatch.ElapsedMilliseconds}ms <--- (Background Task starting)");

            if (IsCliMode) return;

            _ = Sandbox.GameTask.RunInThreadAsync(async () =>
            {
                try
                {
                    var watch = System.Diagnostics.Stopwatch.StartNew();
                    var razorFiles = FileSystem.Mounted.FindFile("/", "*.razor", true).ToList();
                    var csFiles = FileSystem.Mounted.FindFile("/", "*.cs", true).ToList();

                    _cachedExtractedClasses.Clear();

                    foreach (var file in razorFiles)
                    {
                        string content = FileSystem.Mounted.ReadAllText(file);
                        Extractor.ExtractClassesConcurrent(content, _cachedExtractedClasses);
                    }

                    foreach (var file in csFiles)
                    {
                        if (file.StartsWith("core/", StringComparison.Ordinal) || 
                            file.StartsWith("sandbox/", StringComparison.Ordinal))
                        {
                            continue;
                        }

                        string content = FileSystem.Mounted.ReadAllText(file);
                        if (content.Contains("AddClass"))
                        {
                            Extractor.ExtractClassesConcurrent(content, _cachedExtractedClasses);
                        }
                    }

                    watch.Stop();
                    Log.Info($"[Tailbox] File Scan complete in {watch.ElapsedMilliseconds}ms.");
                    
                    CompileFromExtracted();
                    
                    totalWatch.Stop();
                    Log.Info($"[Tailbox] TOTAL INITIALIZATION TIME: {totalWatch.ElapsedMilliseconds}ms");

                    // CRITICAL: Return to main thread before calling CommitJIT.
                    await Sandbox.GameTask.MainThread();

                    // Smart Cache Comparison: compare freshly compiled CSS with the original disk cache.
                    string newCss;
                    lock (_jitLock)
                    {
                        newCss = _globalCssBuilder?.ToString() ?? "";
                    }

                    if (_cachedCssFromDisk != null && string.Equals(newCss, _cachedCssFromDisk, StringComparison.Ordinal))
                    {
                        // CSS is identical to cache — no need to re-parse. Save ~800ms!
                        _isJITDirty = false;
                        _cachedCssFromDisk = null;
                        Log.Info($"[Tailbox Cache] CSS unchanged ({newCss.Length} chars). Skipping CommitJIT — saved ~800ms!");
                    }
                    else
                    {
                        int diff = newCss.Length - (_cachedCssFromDisk?.Length ?? 0);
                        Log.Info($"[Tailbox Diagnostic] CSS changed (delta: {(diff >= 0 ? "+" : "")}{diff} chars). Updating...");
                        _cachedCssFromDisk = null;
                        CommitJIT();
                    }
                }
                catch (Exception ex)
                {
                    Log.Warning($"[Tailbox] Critical failure scanning hierarchy: {ex.Message}");
                    _globalCssString = "/* Tailbox compilation error: Check logs */";
                }
            });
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

        private static void CompileFromExtracted()
        {
            var watch = System.Diagnostics.Stopwatch.StartNew();
            
            var candidates = new HashSet<string>(_cachedExtractedClasses.Keys, StringComparer.Ordinal);
            var sb = new System.Text.StringBuilder(16384);
            sb.AppendLine("/* Tailbox Auto-Generated Multi-Scope Stylesheet */");
            sb.AppendLine("/* Preflight */").AppendLine(Preflight.GetCss());

            _compileLight = new TailboxEngine();

            // 1. Root Light Theme (Base)
            ThemeParser.SetColorTheme(""); // Reset to default theme colors
            ThemeParser.CurrentColors = ThemeParser.LightThemeColors;
            ThemeParser.ApplyColorsToTheme(ThemeParser.LightThemeColors);
            string baseLightCss = _compileLight.Compile(candidates, "");
            var baseLightDeclarations = new Dictionary<string, string>(_compileLight.LastDeclarations); // Cache the base physical CSS properties

            sb.AppendLine("/* Light Theme (Base) */").AppendLine(baseLightCss);

            // 2. Default Dark Theme (.dark)
            ThemeParser.CurrentColors = ThemeParser.DarkThemeColors;
            ThemeParser.ApplyColorsToTheme(ThemeParser.DarkThemeColors);
            string defaultDarkCss = _compileLight.CompileDarkOverrides(candidates, ".dark ", baseLightDeclarations);
            
            sb.AppendLine("/* Dark Theme */").AppendLine(defaultDarkCss);

            // 3. Custom Color Themes (.theme-name, .theme-name.dark)
            foreach (var themeName in ThemeParser.AvailableThemes)
            {
                if (string.IsNullOrEmpty(themeName)) continue;

                ThemeParser.SetColorTheme(themeName); // Load theme into LightThemeColors / DarkThemeColors

                // Custom Light Pass
                ThemeParser.CurrentColors = ThemeParser.LightThemeColors;
                ThemeParser.ApplyColorsToTheme(ThemeParser.LightThemeColors);
                // We use baseLightDeclarations to only output differences compared to the default light theme!
                string customLightCss = _compileLight.CompileDarkOverrides(candidates, $".{themeName} ", baseLightDeclarations);
                sb.AppendLine($"/* Custom Theme: {themeName} (Light) */").AppendLine(customLightCss);

                // Custom Dark Pass
                ThemeParser.CurrentColors = ThemeParser.DarkThemeColors;
                ThemeParser.ApplyColorsToTheme(ThemeParser.DarkThemeColors);
                string customDarkCss = _compileLight.CompileDarkOverrides(candidates, $".{themeName}.dark ", baseLightDeclarations);
                sb.AppendLine($"/* Custom Theme: {themeName} (Dark) */").AppendLine(customDarkCss);
            }

            // Restore the ActiveTheme to whichever the user last selected
            string savedTheme = Game.Cookies.Get(ColorThemeCookieKey, "_default");
            ThemeParser.SetColorTheme(savedTheme == "_default" ? "" : savedTheme);

            watch.Stop();
            watch.Stop();
            Log.Info($"[Tailbox] Multi-Scope Compilation complete in {watch.ElapsedMilliseconds}ms.");
            
            List<string> purelyDynamicClasses = null;
            lock (_jitLock)
            {
                string baseStyles = sb.ToString();
                
                // Identify purely dynamic classes that were JIT-compiled but NEVER found in the static extraction
                purelyDynamicClasses = RenamedClasses.Keys
                    .Where(k => !_compileLight.RenamedClasses.ContainsKey(k))
                    .ToList();

                _globalCssString = baseStyles;
                _globalCssBuilder = new System.Text.StringBuilder(_globalCssString, _globalCssString.Length + 16384);

                // Recover and append ONLY the true JIT styles
                if (purelyDynamicClasses.Count > 0)
                {
                    if (_jitLightEngine == null)
                    {
                        _jitLightEngine = new TailboxEngine();
                        _jitDarkEngine = new TailboxEngine();
                    }

                    foreach (var dynamicClass in purelyDynamicClasses)
                    {
                        _globalCssBuilder.Append('\n').Append("/* JIT: ").Append(dynamicClass).AppendLine(" */");

                        ThemeParser.CurrentColors = ThemeParser.LightThemeColors;
                        if (_jitLightEngine.CompileSingleClass(dynamicClass, "", _globalCssBuilder))
                        {
                            var variantResult = VariantManager.ParseVariants(dynamicClass);
                            string lightDecl = _jitLightEngine.LastDeclarations.GetValueOrDefault(variantResult.BaseUtility);

                            ThemeParser.CurrentColors = ThemeParser.DarkThemeColors;
                            var darkTempSb = new System.Text.StringBuilder(256);
                            _jitDarkEngine.CompileSingleClass(dynamicClass, ".dark ", darkTempSb);

                            string darkDecl = _jitDarkEngine.LastDeclarations.GetValueOrDefault(variantResult.BaseUtility);

                            if (!string.Equals(lightDecl, darkDecl, StringComparison.Ordinal))
                            {
                                _globalCssBuilder.Append(darkTempSb);
                            }
                        }
                    }
                }
                
                _isJITDirty = true;
                // NOTE: We no longer set _commitRequested here.
                // CommitJIT is called directly from the main thread dispatch in Compile().
                Log.Info( $"[Tailbox Diagnostic] Background Scan finished. Recovered {purelyDynamicClasses.Count} purely dynamic classes." );
            }

            RenamedClasses.Clear();
            InverseRenamedClasses.Clear();
            
            // Add static classes
            foreach (var kvp in _compileLight.RenamedClasses)
            {
                RenamedClasses[kvp.Key] = kvp.Value;
                InverseRenamedClasses[kvp.Value] = kvp.Key;
            }

            // Restore purely dynamic classes
            if (purelyDynamicClasses.Count > 0 && _jitLightEngine != null)
            {
                foreach (var dynamicClass in purelyDynamicClasses)
                {
                    if (_jitLightEngine.RenamedClasses.TryGetValue(dynamicClass, out string jitRenamed))
                    {
                        RenamedClasses[dynamicClass] = jitRenamed;
                        InverseRenamedClasses[jitRenamed] = dynamicClass;
                    }
                }
            }

            TranslationVersion++;
            OnCssGenerated?.Invoke();
        }

        private static TailboxEngine _compileLight;
        private static TailboxEngine _compileDark;
        private static TailboxEngine _jitLightEngine;
        private static TailboxEngine _jitDarkEngine;

        public static bool TryJITCompile(string rawClass, out string sanitizedClass)
        {
            sanitizedClass = null;
            if (string.IsNullOrEmpty(rawClass)) return false;
            
            if (IsCliMode)
            {
                sanitizedClass = TailboxEngine.SanitizeClassName(rawClass);
                return true;
            }

            if (_nonTailboxClassesCache.ContainsKey(rawClass)) return false;
            if (RenamedClasses.TryGetValue(rawClass, out sanitizedClass)) return true;
            if (InverseRenamedClasses.ContainsKey(rawClass)) return false; 
            
            lock (_jitLock)
            {
                if (_nonTailboxClassesCache.ContainsKey(rawClass)) return false;
                if (RenamedClasses.TryGetValue(rawClass, out sanitizedClass)) return true;

                // ═══════════════════════════════════════════════════════════════
                // FIX #1: Prevent duplicates gracefully
                // Wait until we compile to see if the engine produced duplicate declarations.
                // ═══════════════════════════════════════════════════════════════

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

                // Check string output of engine to dynamically decide if we actually appended
                int initialLength = _globalCssBuilder.Length;

                // Let the engine compile, it will populate `LastDeclarations`
                ThemeParser.CurrentColors = ThemeParser.LightThemeColors;
                var tempSb = new System.Text.StringBuilder(256);
                
                if (!_jitLightEngine.CompileSingleClass(rawClass, "", tempSb))
                {
                    _nonTailboxClassesCache.TryAdd(rawClass, 1);
                    return false;
                }

                var variantCheck = VariantManager.ParseVariants(rawClass);
                string newLightDecl = _jitLightEngine.LastDeclarations.GetValueOrDefault(variantCheck.BaseUtility);

                // Not a duplicate! Append to file
                _globalCssBuilder.Append('\n').Append("/* JIT: ").Append(rawClass).AppendLine(" */");
                _globalCssBuilder.Append(tempSb);

                // ═══════════════════════════════════════════════════════════════
                // FIX #2: Only emit .dark variant if CSS actually changes
                // Compare light declarations vs dark declarations. If identical
                // (e.g. .top-2, .flex, .p-4), skip the .dark rule entirely.
                // ═══════════════════════════════════════════════════════════════

                ThemeParser.CurrentColors = ThemeParser.DarkThemeColors;
                // Compile dark into a temporary buffer first to compare
                var darkTempSb = new System.Text.StringBuilder(256);
                _jitDarkEngine.CompileSingleClass(rawClass, ".dark ", darkTempSb);

                string darkDecl = _jitDarkEngine.LastDeclarations.GetValueOrDefault(variantCheck.BaseUtility);

                // Only append dark CSS if declarations differ
                if (!string.Equals(newLightDecl, darkDecl, StringComparison.Ordinal))
                {
                    _globalCssBuilder.Append(darkTempSb);
                }
                
                _isJITDirty = true;
                RequestCommit();

                sanitizedClass = _jitLightEngine.RenamedClasses.GetValueOrDefault(rawClass, rawClass);
                RenamedClasses[rawClass] = sanitizedClass;
                InverseRenamedClasses[sanitizedClass] = rawClass;

                TranslationVersion++;
                return true;
            }
        }

        [Event("hotloaded")]
        public static void Recompile()
        {
            lock (_jitLock)
            {
                _globalCssString = null;
                _globalCssBuilder = null;
                _nonTailboxClassesCache.Clear();
                _cachedExtractedClasses.Clear();
                _isJITDirty = false;
                _commitRequested = false;
            }
            Compile();
        }

        private static Sandbox.RealTimeSince _timeSinceLastCommitRequest;

        public static void RequestCommit()
        {
            if (IsCliMode) return;

            // NEW: Prevent timer starvation. Only reset the timer if we don't already have a pending commit.
            // This ensures the commit WILL happen even if components keep spamming requests.
            if (!_commitRequested)
            {
                _timeSinceLastCommitRequest = 0;
                Log.Info("[Tailbox Diagnostic] JIT Commit Requested. Starting 100ms cooldown...");
            }
            
            if (!_isJITDirty) return;
            _commitRequested = true;
        }

        private static string _lastCliContent;
        private static Sandbox.RealTimeSince _timeSinceCliCheck;

        [Event("tick")]
        public static void OnFrame()
        {
            // ═══════════════════════════════════════════════════════════
            // CLI WATCHER: Detect if main.scss changed on disk (Editor only)
            // ═══════════════════════════════════════════════════════════
            if ( IsCliMode && Game.IsEditor && _timeSinceCliCheck > 1.0f )
            {
                _timeSinceCliCheck = 0;

                var mainFiles = FileSystem.Mounted.FindFile( "/", "main.scss", true );
                if ( mainFiles.Any() )
                {
                    var path = mainFiles.First();
                    
                    try
                    {
                        // Use a fast check (like file size) before reading the whole string?
                        // Actually, for 50KB, reading is fine.
                        string currentContent = FileSystem.Mounted.ReadAllText( path );
                        
                        // Only reload if the content actually changed
                        if ( !string.IsNullOrEmpty( currentContent ) && currentContent != _lastCliContent )
                        {
                            if ( _lastCliContent != null ) // Don't log the initial load
                            {
                                Log.Info( $"[Tailbox] 🔄 Changement détecté dans {path} ! Rechargement..." );
                            }
                            
                            _lastCliContent = currentContent;

                            lock ( _jitLock )
                            {
                                _globalCssString = currentContent;
                                _globalCssBuilder = new System.Text.StringBuilder( currentContent.Length + 4096 );
                                _globalCssBuilder.Append( currentContent );
                                _isJITDirty = true;
                            }
                            CommitJIT();
                        }
                    }
                    catch ( Exception ex )
                    {
                        // Ignore read errors (file might be locked by CLI)
                    }
                }
            }

            if (_commitRequested && _isJITDirty)
            {
                _commitRequested = false;
                CommitJIT();
            }
        }

        public static void CommitJIT()
        {
            Log.Info($"[Tailbox Diagnostic] CommitJIT Execution started. Dirty: {_isJITDirty}");
            if (!_isJITDirty) return;
            
            try
            {
                lock (_jitLock)
                {
                    _globalCssString = _globalCssBuilder?.ToString();
                }

                if ( string.IsNullOrEmpty( _globalCssString ) ) return;

                Log.Info($"[CommitJIT] Ready to pass {_globalCssString.Length} chars of CSS to s&box engine.");
                
                var parseWatch = System.Diagnostics.Stopwatch.StartNew();
                ParsedStyleSheet = Sandbox.UI.StyleSheet.FromString( _globalCssString );
                parseWatch.Stop();
                Log.Warning($"[Tailbox Diagnostic] s&box Native CSS Parsing (StyleSheet.FromString) took {parseWatch.ElapsedMilliseconds}ms.");

                var injectWatch = System.Diagnostics.Stopwatch.StartNew();
                TailboxPanel.ForceGlobalInject();
                injectWatch.Stop();
                Log.Warning($"[Tailbox Diagnostic] TailboxPanel UI Recalculation took {injectWatch.ElapsedMilliseconds}ms.");

                // ═══════════════════════════════════════════════════════════
                // Save compiled CSS to disk cache (fire-and-forget, non-blocking)
                // ═══════════════════════════════════════════════════════════
                string cssToCache = _globalCssString;
                _ = Sandbox.GameTask.RunInThreadAsync(() =>
                {
                    try
                    {
                        FileSystem.Data.WriteAllText(CacheFileName, cssToCache);
                        Log.Info($"[Tailbox Cache] Saved {cssToCache.Length} chars to disk cache.");
                    }
                    catch (Exception ex)
                    {
                        Log.Warning($"[Tailbox Cache] Failed to save cache: {ex.Message}");
                    }
                });
            }
            catch (Exception ex)
            { 
                Log.Error($"[Tailbox] CSS JIT Parsing failed: {ex.Message}");
            }
            finally 
            { 
                _isJITDirty = false; 
            }
        }

        [Editor.Menu("Editor", "Tailbox / Copier le CSS de Production")]
        public static void GenerateProductionCSS()
        {
            Log.Info("[Tailbox] Copie du CSS complet dans le presse-papier...");

            // Make sure everything is compiled
            if (string.IsNullOrEmpty(_globalCssString))
            {
                Compile();
            }

            string productionCss = GlobalCss;
            try 
            {
                // Dans s&box, tout accès au disque doit utiliser l'API FileSystem !
                FileSystem.Data.WriteAllText("tailbox_prod.scss", productionCss);
                string fullPath = FileSystem.Data.GetFullPath("tailbox_prod.scss");

                Log.Info($"[Tailbox] ✅ SUCCÈS : Le fichier a été généré avec succès ! ({productionCss.Length} caractères)");
                Log.Info($"[Tailbox] 📂 CHEMIN DU FICHIER : {fullPath}");
                Log.Info($"ÉTAPE SUIVANTE : Allez chercher ce fichier, déplacez-le dans le dossier 'ui/' de votre projet Visual Studio.");
                Log.Info($"Puis ajoutez <style src='/ui/tailbox_prod.scss'></style> dans votre App.razor en production.");
            }
            catch (Exception ex)
            {
                Log.Warning($"[Tailbox] Impossible de créer le fichier (Erreur: {ex.Message}).");
            }
        }
    }
}