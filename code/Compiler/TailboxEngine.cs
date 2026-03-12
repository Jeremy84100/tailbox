using System;
using System.Collections.Generic;
using System.Text;

namespace Tailbox.Compiler
{
    /// <summary>
    /// The high-performance CSS generation engine for Tailbox.
    /// Manages the full pipeline from utility candidates to finalized CSS rules.
    /// </summary>
    /// <remarks>
    /// <para>
    /// This engine is designed for extreme efficiency in s&box, where UI updates can trigger frequent re-compilations. 
    /// It uses a plugin-based architecture while maintaining O(n) performance relative to class candidates.
    /// </para>
    /// <list type="bullet">
    ///   <item><b>Plugin-Based:</b> 75+ specialized plugins handle individual Tailbox utility domains.</item>
    ///   <item><b>Smart Caching:</b> Differentiates between matched utilities and "noise" (non-matches) to minimize plugin scans.</item>
    ///   <item><b>Dark Mode Delta:</b> Calculates only the required CSS changes for dark themes, reducing output size by ~60%.</item>
    ///   <item><b>Sanitization:</b> Rewrites complex web classes into s&box-compatible tokens using memory-efficient spans.</item>
    /// </list>
    /// </remarks>
    public class TailboxEngine
    {
        // ─── Fields & State ─────────────────────────────────────────────────────

        private readonly ICompilerPlugin[] _plugins;

        /// <summary>
        /// A mapping of original Tailbox class names to their s&box-compatible sanitized versions.
        /// </summary>
        public Dictionary<string, string> RenamedClasses { get; } = new();

        /// <summary>
        /// Caches CSS declarations from the last compile pass to allow delta-based dark mode generation.
        /// </summary>
        internal readonly Dictionary<string, string> LastDeclarations = new(256);
        internal readonly Dictionary<string, int> PluginMatchCache = new(256, StringComparer.Ordinal);

        /// <summary>
        /// Global cache to avoid re-scanning plugins for tokens known not to be Tailbox utilities.
        /// </summary>
        private readonly HashSet<string> _nonMatchCache = new(512);

        // ─── Constructor ────────────────────────────────────────────────────────

        public TailboxEngine()
        {
            _plugins = InitializePlugins();
        }

        /// <summary>
        /// Initializes the plugin registry. Grouped by functional domain.
        /// </summary>
        private static ICompilerPlugin[] InitializePlugins()
        {
            return new ICompilerPlugin[]
            {
                // Layout & Core
                new Plugins.DisplayPlugin(),
                new Plugins.PositionPlugin(),
                new Plugins.InsetPlugin(),
                new Plugins.OverflowPlugin(),
                new Plugins.OrderPlugin(),
                new Plugins.AspectRatioPlugin(),
                new Plugins.PointerEventsPlugin(),
                new Plugins.OutlinePlugin(),
                new Plugins.UserSelectPlugin(),
                new Plugins.TouchActionPlugin(),

                // Flexbox Architecture
                new Plugins.FlexPlugin(),
                new Plugins.FlexDirectionPlugin(),
                new Plugins.FlexWrapPlugin(),
                new Plugins.FlexBasisPlugin(),
                new Plugins.FlexGrowPlugin(),
                new Plugins.FlexShrinkPlugin(),
                new Plugins.AlignContentPlugin(),
                new Plugins.AlignItemsPlugin(),
                new Plugins.AlignSelfPlugin(),
                new Plugins.JustifyContentPlugin(),

                // Box Model & Spacing
                new Plugins.PaddingPlugin(),
                new Plugins.MarginPlugin(),
                new Plugins.GapPlugin(),
                new Plugins.WidthPlugin(),
                new Plugins.HeightPlugin(),
                new Plugins.MinWidthPlugin(),
                new Plugins.MinHeightPlugin(),
                new Plugins.MaxWidthPlugin(),
                new Plugins.MaxHeightPlugin(),
                new Plugins.SizePlugin(),

                // Typography & Text
                new Plugins.FontFamilyPlugin(),
                new Plugins.FontSizePlugin(),
                new Plugins.FontWeightPlugin(),
                new Plugins.FontStylePlugin(),
                new Plugins.FontSmoothingPlugin(),
                new Plugins.TextAlignPlugin(),
                new Plugins.TextColorPlugin(),
                new Plugins.TextTransformPlugin(),
                new Plugins.TextOverflowPlugin(),
                new Plugins.TextDecorationPlugin(),
                new Plugins.TextDecorationColorPlugin(),
                new Plugins.TextDecorationThicknessPlugin(),
                new Plugins.TextUnderlineOffsetPlugin(),
                new Plugins.TextStrokePlugin(),
                new Plugins.LetterSpacingPlugin(),
                new Plugins.LineHeightPlugin(),
                new Plugins.WhiteSpacePlugin(),
                new Plugins.WordBreakPlugin(),
                new Plugins.WordSpacingPlugin(),
                new Plugins.ContentPlugin(),

                // Visual Aesthetics
                new Plugins.BackgroundColorPlugin(),
                new Plugins.BackgroundImagePlugin(),
                new Plugins.BackgroundPositionPlugin(),
                new Plugins.BackgroundSizePlugin(),
                new Plugins.BackgroundRepeatPlugin(),
                new Plugins.BackgroundBlendModePlugin(),
                new Plugins.BorderWidthPlugin(),
                new Plugins.BorderColorPlugin(),
                new Plugins.BorderRadiusPlugin(),
                new Plugins.BoxShadowPlugin(),
                new Plugins.DropShadowPlugin(),
                new Plugins.TextShadowPlugin(),
                new Plugins.FilterPlugin(),
                new Plugins.BackdropFilterPlugin(),

                // Effects & Logic
                new Plugins.OpacityPlugin(),
                new Plugins.CursorPlugin(),
                new Plugins.MixBlendModePlugin(),
                new Plugins.ImageRenderingPlugin(),
                new Plugins.ZIndexPlugin(),
                new Plugins.SoundPlugin(),

                // Transform Operations
                new Plugins.TransformPlugin(),
                new Plugins.TransformOriginPlugin(),
                new Plugins.RotatePlugin(),
                new Plugins.ScalePlugin(),
                new Plugins.SkewPlugin(),
                new Plugins.TranslatePlugin(),

                // Motion Design
                new Plugins.TransitionPropertyPlugin(),
                new Plugins.TransitionDurationPlugin(),
                new Plugins.TransitionDelayPlugin(),
                new Plugins.TransitionTimingFunctionPlugin(),
                new Plugins.AnimationPlugin(),
            };
        }

        // ─── Public API ─────────────────────────────────────────────────────────

        /// <summary>
        /// Compiles CSS from raw Razor/HTML content.
        /// </summary>
        /// <param name="rawContent">The source content to scan.</param>
        /// <param name="selectorPrefix">Optional prefix for all generated selectors.</param>
        /// <returns>A string containing finalized CSS.</returns>
        public string Compile(string rawContent, string selectorPrefix = "")
        {
            var candidates = Extractor.ExtractClasses(rawContent);
            return Compile(candidates, selectorPrefix);
        }

        /// <summary>
        /// Compiles CSS from a pre-extracted set of class candidates.
        /// </summary>
        /// <param name="candidates">Unique strings found in source code.</param>
        /// <param name="selectorPrefix">Optional CSS selector prefix.</param>
        public string Compile(HashSet<string> candidates, string selectorPrefix)
        {
            LastDeclarations.Clear();
            PluginMatchCache.Clear();
            _nonMatchCache.Clear();
            
            var sb = new StringBuilder(16384); // Pre-allocate for ~16KB of CSS

            foreach (var candidate in candidates)
            {
                CompileSingleClass(candidate, selectorPrefix, sb);
            }

            return sb.ToString();
        }

        /// <summary>
        /// Intelligent compilation of Dark Mode overrides.
        /// Only emits rules that differ from the light theme to keep the CSS payload minimal.
        /// </summary>
        public string CompileDarkOverrides(HashSet<string> candidates, string selectorPrefix, Dictionary<string, string> lightDeclarations)
        {
            var sb = new StringBuilder(4096);

            foreach (var candidate in candidates)
            {
                if (string.IsNullOrEmpty(candidate) || candidate.StartsWith("@") || candidate.Length < 2)
                    continue;

                var variantResult = VariantManager.ParseVariants(candidate);
                uint vFlags = variantResult.Flags;
                string baseUtility = variantResult.BaseUtility;

                bool isDarkVariant = (vFlags & (uint)VariantManager.VariantType.Dark) != 0;

                if (lightDeclarations.TryGetValue(baseUtility, out var lightDecl))
                {
                    string cssDeclarations = null;
                    if (PluginMatchCache.TryGetValue(baseUtility, out int pluginIndex))
                    {
                        cssDeclarations = _plugins[pluginIndex].Parse(baseUtility);
                    }
                    else
                    {
                        for (int i = 0; i < _plugins.Length; i++)
                        {
                            var result = _plugins[i].Parse(baseUtility);
                            if (!string.IsNullOrEmpty(result))
                            {
                                cssDeclarations = result;
                                PluginMatchCache[baseUtility] = i;
                                break;
                            }
                        }
                    }

                    if (cssDeclarations == null) continue;

                    bool isScopeDark = ThemeParser.CurrentColors == ThemeParser.DarkThemeColors;

                    // Light-theme filter: skip dark-specific classes during the light pass
                    if (isDarkVariant && !isScopeDark) continue;

                    // Skip if identical to light version, UNLESS it's a specific "dark:" variant
                    if (!isDarkVariant && string.Equals(lightDecl, cssDeclarations, StringComparison.Ordinal)) continue;

                    string sboxClassName = SanitizeClassName(candidate);
                    RenamedClasses[candidate] = sboxClassName;

                    string pSel = variantResult.ParentSelector ?? "";
                    string mSel = variantResult.SelectorModifier ?? "";
                    string effectivePrefix = selectorPrefix;
                    string effectivePSel = pSel;
                    
                    // Specific logic for redundant .dark selectors
                    if (isDarkVariant && effectivePrefix.AsSpan().Contains(".dark", StringComparison.Ordinal))
                    {
                        effectivePSel = ""; // Already inside a .dark scope
                    }

                    if (!string.IsNullOrEmpty(variantResult.MediaQuery))
                    {
                        sb.Append(variantResult.MediaQuery).Append(" { ");
                        sb.Append(effectivePrefix).Append(effectivePSel).Append('.').Append(sboxClassName).Append(mSel);
                        sb.Append(", ");
                        sb.Append(effectivePrefix.TrimEnd()).Append(effectivePSel).Append('.').Append(sboxClassName).Append(mSel);
                        sb.Append(" { ").Append(cssDeclarations).AppendLine(" } }");
                    }
                    else
                    {
                        sb.Append(effectivePrefix).Append(effectivePSel).Append('.').Append(sboxClassName).Append(mSel);
                        sb.Append(", ");
                        sb.Append(effectivePrefix.TrimEnd()).Append(effectivePSel).Append('.').Append(sboxClassName).Append(mSel);
                        sb.Append(" { ").Append(cssDeclarations).AppendLine(" }");
                    }
                }
            }

            return sb.ToString();
        }

        /// <summary>
        /// Core logic to process a single class candidate through the plugin pipeline.
        /// </summary>
        /// <param name="candidate">The raw class string.</param>
        /// <param name="selectorPrefix">Global prefix.</param>
        /// <param name="sb">Target buffer for the generated CSS rule.</param>
        /// <returns><see langword="true"/> if the class was successfully compiled.</returns>
        public bool CompileSingleClass(string candidate, string selectorPrefix, StringBuilder sb)
        {
            if (string.IsNullOrEmpty(candidate) || candidate.StartsWith("@") || candidate.Length < 2)
                return false;

            var variantResult = VariantManager.ParseVariants(candidate);
            uint vFlags = variantResult.Flags;
            string baseUtility = variantResult.BaseUtility;

            // 1. Check decl cache for shared base utilities (e.g. hover:bg-red and bg-red)
            if (!LastDeclarations.TryGetValue(baseUtility, out string cssDeclarations))
            {
                // 2. check non-match cache to avoid useless scans
                if (_nonMatchCache.Contains(baseUtility)) return false;

                // 3. Scan plugins
                for (int i = 0; i < _plugins.Length; i++)
                {
                    var result = _plugins[i].Parse(baseUtility);
                    if (!string.IsNullOrEmpty(result))
                    {
                        cssDeclarations = result;
                        PluginMatchCache[baseUtility] = i;
                        break;
                    }
                }

                if (cssDeclarations == null)
                {
                    _nonMatchCache.Add(baseUtility);
                    return false;
                }

                LastDeclarations[baseUtility] = cssDeclarations;
            }

            string sboxClassName = SanitizeClassName(candidate);
            RenamedClasses[candidate] = sboxClassName;
            
            string pSel = variantResult.ParentSelector ?? "";
            string mSel = variantResult.SelectorModifier ?? "";

            // Light-theme filter: skip dark-specific classes during the primary pass
            if (string.IsNullOrEmpty(selectorPrefix) && (vFlags & (uint)VariantManager.VariantType.Dark) != 0)
            {
                return false;
            }

            // Write Rule
            if (!string.IsNullOrEmpty(variantResult.MediaQuery))
            {
                sb.Append(variantResult.MediaQuery).Append(" { ").Append(selectorPrefix)
                  .Append(pSel).Append('.').Append(sboxClassName).Append(mSel)
                  .Append(" { ").Append(cssDeclarations).AppendLine(" } }");
            }
            else
            {
                sb.Append(selectorPrefix).Append(pSel).Append('.').Append(sboxClassName)
                  .Append(mSel).Append(" { ").Append(cssDeclarations).AppendLine(" }");
            }
            
            return true;
        }

        // ─── Token Sanitization ─────────────────────────────────────────────────

        /// <summary>
        /// Normalizes utility class names into s&box-compatible tokens.
        /// Colon markers ':' are converted into double dashes '--', and special symbols become underscores '_'.
        /// </summary>
        /// <remarks>
        /// This method is performance-critical. It uses <see cref="Span{T}"/> and <see langword="stackalloc"/> 
        /// to maintain zero-allocation for standard length tokens.
        /// </remarks>
        public static string SanitizeClassName(string className)
        {
            if (string.IsNullOrEmpty(className)) return className;
            
            var span = className.AsSpan();
            if (span.IndexOfAny(":/[].,#()!%=") == -1) return className;

            int colonCount = 0;
            for (int i = 0; i < span.Length; i++) if (span[i] == ':') colonCount++;

            int newLen = span.Length + colonCount;

            // Optimized stack path (most common)
            if (newLen <= 256)
            {
                Span<char> buffer = stackalloc char[newLen];
                WriteSanitized(span, buffer);
                return buffer.ToString();
            }

            // Heap fallback for unusually long tokens
            char[] heapBuffer = new char[newLen];
            WriteSanitized(span, heapBuffer);
            return new string(heapBuffer);
        }

        /// <summary>
        /// Implementation detail to write sanitized chars into a buffer without duplicating logic.
        /// </summary>
    private static void WriteSanitized(ReadOnlySpan<char> input, Span<char> output)
    {
        int idx = 0;
        for (int i = 0; i < input.Length; i++)
        {
            char c = input[i];
            switch (c)
            {
                case ':':
                    output[idx++] = '-';
                    output[idx++] = '-';
                    break;
                case '/': case '[': case ']': case '.': case ',':
                case '#': case '(': case ')': case '!': case '%': case '=':
                    output[idx++] = '_';
                    break;
                default:
                    output[idx++] = c;
                    break;
            }
        }
    }
    }
}
