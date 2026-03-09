using System;
using System.Collections.Generic;

namespace Tailbox.Compiler.Plugins
{
    public sealed class FilterPlugin : ICompilerPlugin
    {
        public string Name => "filter";

        public string Parse(string utility)
        {
            if (string.IsNullOrEmpty(utility) || utility.Length < 5) return null;

            ReadOnlySpan<char> span = utility.AsSpan();
            bool important = false;

            if (span[0] == '!')
            {
                important = true;
                span = span.Slice(1);
                if (span.Length < 5) return null;
            }
            
            string importantSuffix = important ? " !important;" : ";";

            if (span.SequenceEqual("filter-none")) return string.Concat("filter: none", importantSuffix);
            if (span.SequenceEqual("filter")) return null;

            if (span.StartsWith("blur-")) 
                return ResolveAndConcat("filter-blur: ", span.Slice(5), DefaultTheme.Blur, importantSuffix);
            
            if (span.StartsWith("brightness-")) 
                return ResolveAndConcat("filter-brightness: ", span.Slice(11), DefaultTheme.Brightness, importantSuffix);
            
            if (span.StartsWith("contrast-")) 
                return ResolveAndConcat("filter-contrast: ", span.Slice(9), DefaultTheme.Contrast, importantSuffix);
            
            if (span.StartsWith("hue-rotate-")) 
                return ResolveAndConcat("filter-hue-rotate: ", span.Slice(11), DefaultTheme.HueRotate, importantSuffix);
            
            if (span.StartsWith("invert-")) 
                return ResolveAndConcat("filter-invert: ", span.Slice(7), DefaultTheme.Invert, importantSuffix);
            
            if (span.StartsWith("saturate-")) 
                return ResolveAndConcat("filter-saturate: ", span.Slice(9), DefaultTheme.Saturate, importantSuffix);
            
            if (span.StartsWith("sepia-")) 
                return ResolveAndConcat("filter-sepia: ", span.Slice(6), DefaultTheme.Sepia, importantSuffix);

            if (span.StartsWith("filter-tint-")) 
                return string.Concat("filter-tint: ", span.Slice(12), importantSuffix);
                
            if (span.StartsWith("filter-border-color-")) 
                return string.Concat("filter-border-color: ", span.Slice(20), importantSuffix);
                
            if (span.StartsWith("filter-border-width-")) 
                return string.Concat("filter-border-width: ", span.Slice(20), importantSuffix);

            return null;
        }

        private string ResolveAndConcat(string property, ReadOnlySpan<char> key, Dictionary<string, string> theme, string importantSuffix)
        {
            if (key.Length >= 2 && key[0] == '[' && key[key.Length - 1] == ']')
            {
                ReadOnlySpan<char> inner = key.Slice(1, key.Length - 2);
                if (inner.Contains('_'))
                {
                    Span<char> replaced = stackalloc char[inner.Length];
                    for (int i = 0; i < inner.Length; i++)
                    {
                        replaced[i] = inner[i] == '_' ? ' ' : inner[i];
                    }
                    return string.Concat(property, replaced, importantSuffix);
                }
                return string.Concat(property, inner, importantSuffix);
            }

            string keyStr = key.ToString();
            if (theme.TryGetValue(keyStr, out string val))
            {
                return string.Concat(property, val, importantSuffix);
            }
            
            return string.Concat(property, keyStr, importantSuffix);
        }
    }
}
