using System;

namespace Tailbox.Compiler.Plugins
{
    public sealed class AspectRatioPlugin : ICompilerPlugin
    {
        public string Name => "aspectRatio";

        public string Parse(string utility)
        {
            if (string.IsNullOrEmpty(utility) || utility.Length < 8) 
                return null;

            ReadOnlySpan<char> span = utility.AsSpan();
            bool important = false;

            if (span[0] == '!')
            {
                important = true;
                span = span.Slice(1);
                if (span.Length < 8) return null;
            }

            if (span[0] != 'a' || !span.StartsWith("aspect-")) return null;

            ReadOnlySpan<char> suffix = span.Slice(7);
            string importantSuffix = important ? " !important;" : ";";
            
            if (suffix.Length >= 2 && suffix[0] == '[' && suffix[suffix.Length - 1] == ']')
            {
                ReadOnlySpan<char> inner = suffix.Slice(1, suffix.Length - 2);
                if (inner.Contains('_'))
                {
                    Span<char> replaced = stackalloc char[inner.Length];
                    for (int i = 0; i < inner.Length; i++)
                    {
                        replaced[i] = inner[i] == '_' ? ' ' : inner[i];
                    }
                    return string.Concat("aspect-ratio: ", replaced, importantSuffix);
                }
                
                return string.Concat("aspect-ratio: ", inner, importantSuffix);
            }

            return suffix switch
            {
                "auto" => important ? "aspect-ratio: auto !important;" : "aspect-ratio: auto;",
                "square" => important ? "aspect-ratio: 1/1 !important;" : "aspect-ratio: 1/1;",
                "video" => important ? "aspect-ratio: 16/9 !important;" : "aspect-ratio: 16/9;",
                _ => string.Concat("aspect-ratio: ", suffix, importantSuffix)
            };
        }
    }
}
