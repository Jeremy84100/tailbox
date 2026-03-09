using System.Collections.Generic;

namespace Tailbox.Compiler.Plugins
{
    public sealed class MixBlendModePlugin : ICompilerPlugin
    {
        public string Name => "mixBlendMode";

        public string Parse(string utility)
        {
            if (string.IsNullOrEmpty(utility) || utility.Length < 16) 
                return null;

            ReadOnlySpan<char> span = utility.AsSpan();
            bool important = false;

            if (span[0] == '!')
            {
                important = true;
                span = span.Slice(1);
                if (span.Length < 16) return null;
            }

            if (span[0] != 'm' || !span.StartsWith("mix-blend-"))
                return null;

            ReadOnlySpan<char> suffix = span.Slice(10);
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
                    return string.Concat("mix-blend-mode: ", replaced, importantSuffix);
                }
                
                return string.Concat("mix-blend-mode: ", inner, importantSuffix);
            }

            return suffix switch
            {
                "normal"   => important ? "mix-blend-mode: normal !important;" : "mix-blend-mode: normal;",
                "multiply" => important ? "mix-blend-mode: multiply !important;" : "mix-blend-mode: multiply;",
                "lighten"  => important ? "mix-blend-mode: lighten !important;" : "mix-blend-mode: lighten;",
                _ => null
            };
        }
    }
}

