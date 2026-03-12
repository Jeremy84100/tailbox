using System;
using System.Collections.Generic;

namespace Tailbox.Compiler.Plugins
{
    public sealed class BackdropFilterPlugin : ICompilerPlugin
    {
        public string Name => "backdropFilter";

        public string Parse(string utility)
        {
            if (string.IsNullOrEmpty(utility) || utility.Length < 10) 
                return null;

            ReadOnlySpan<char> span = utility.AsSpan();
            bool important = false;

            if (span[0] == '!')
            {
                important = true;
                span = span.Slice(1);
                if (span.Length < 10) return null;
            }

            if (span[0] != 'b' || !span.StartsWith("backdrop-")) return null;

            if (span.SequenceEqual("backdrop-filter")) return null;
            
            string importantSuffix = important ? " !important;" : ";";

            if (span.SequenceEqual("backdrop-filter-none")) return string.Concat("backdrop-filter: none", importantSuffix);
            
            if (span.StartsWith("backdrop-blur-") && span.Length > 14) 
                return string.Concat("backdrop-filter: blur(", ResolveTheme(span.Slice(14), DefaultTheme.Blur), ")", importantSuffix);
            
            if (span.StartsWith("backdrop-brightness-") && span.Length > 20) 
                return string.Concat("backdrop-filter: brightness(", ResolveTheme(span.Slice(20), DefaultTheme.Brightness), ")", importantSuffix);
            
            if (span.StartsWith("backdrop-contrast-") && span.Length > 18) 
                return string.Concat("backdrop-filter: contrast(", ResolveTheme(span.Slice(18), DefaultTheme.Contrast), ")", importantSuffix);
            
            if (span.StartsWith("backdrop-hue-rotate-") && span.Length > 20) 
                return string.Concat("backdrop-filter: hue-rotate(", ResolveTheme(span.Slice(20), DefaultTheme.HueRotate), ")", importantSuffix);
            
            if (span.StartsWith("backdrop-invert-") && span.Length > 16) 
                return string.Concat("backdrop-filter: invert(", ResolveTheme(span.Slice(16), DefaultTheme.Invert), ")", importantSuffix);
            
            if (span.StartsWith("backdrop-saturate-") && span.Length > 18) 
                return string.Concat("backdrop-filter: saturate(", ResolveTheme(span.Slice(18), DefaultTheme.Saturate), ")", importantSuffix);
            
            if (span.StartsWith("backdrop-sepia-") && span.Length > 15) 
                return string.Concat("backdrop-filter: sepia(", ResolveTheme(span.Slice(15), DefaultTheme.Sepia), ")", importantSuffix);


            return null;
        }

        private string ResolveTheme(ReadOnlySpan<char> key, Dictionary<string, string> theme)
        {
            if (theme.TryGetValue(key.ToString(), out string val)) return val;
            
            if (key.Length >= 2 && key[0] == '[' && key[key.Length - 1] == ']')
            {
                ReadOnlySpan<char> inner = key.Slice(1, key.Length - 2);
                if (inner.Contains('_'))
                {
                    return inner.ToString().Replace('_', ' ');
                }
                return inner.ToString();
            }
            
            return key.ToString();
        }
    }
}
