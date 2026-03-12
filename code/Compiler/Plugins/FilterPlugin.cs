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

            if (span.StartsWith("blur-") && span.Length > 5) 
                return ResolveAndConcat("filter: blur(", span.Slice(5), DefaultTheme.Blur, ")", importantSuffix);
            
            if (span.StartsWith("brightness-") && span.Length > 11) 
                return ResolveAndConcat("filter: brightness(", span.Slice(11), DefaultTheme.Brightness, ")", importantSuffix);
            
            if (span.StartsWith("contrast-") && span.Length > 9) 
                return ResolveAndConcat("filter: contrast(", span.Slice(9), DefaultTheme.Contrast, ")", importantSuffix);
            
            if (span.StartsWith("hue-rotate-") && span.Length > 11) 
                return ResolveAndConcat("filter: hue-rotate(", span.Slice(11), DefaultTheme.HueRotate, ")", importantSuffix);
            
            if (span.StartsWith("invert-") && span.Length > 7) 
                return ResolveAndConcat("filter: invert(", span.Slice(7), DefaultTheme.Invert, ")", importantSuffix);
            
            if (span.StartsWith("saturate-") && span.Length > 9) 
                return ResolveAndConcat("filter: saturate(", span.Slice(9), DefaultTheme.Saturate, ")", importantSuffix);
            
            if (span.StartsWith("sepia-") && span.Length > 6) 
                return ResolveAndConcat("filter: sepia(", span.Slice(6), DefaultTheme.Sepia, ")", importantSuffix);



            if (span.StartsWith("filter-tint-") && span.Length > 12) 
                return string.Concat("filter-tint: ", span.Slice(12).ToString(), importantSuffix);
                
            if (span.StartsWith("filter-border-color-") && span.Length > 20) 
                return string.Concat("filter-border-color: ", span.Slice(20).ToString(), importantSuffix);
                
            if (span.StartsWith("filter-border-width-") && span.Length > 20) 
                return string.Concat("filter-border-width: ", span.Slice(20).ToString(), importantSuffix);

            return null;
        }

        private string ResolveAndConcat(string property, ReadOnlySpan<char> key, Dictionary<string, string> theme, string suffix, string importantSuffix)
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
                    return string.Concat(property, replaced, suffix, importantSuffix);
                }
                return string.Concat(property, inner, suffix, importantSuffix);
            }

            string keyStr = key.ToString();
            if (theme.TryGetValue(keyStr, out string val))
            {
                return string.Concat(property, val, suffix, importantSuffix);
            }
            
            return string.Concat(property, keyStr, suffix, importantSuffix);
        }

    }
}
