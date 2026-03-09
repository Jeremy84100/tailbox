using System.Collections.Generic;

namespace Tailbox.Compiler.Plugins
{
    public sealed class OverflowPlugin : ICompilerPlugin
    {
        public string Name => "overflow";

        public string Parse(string utility)
        {
            if (string.IsNullOrEmpty(utility) || utility.Length < 13) 
                return null;

            ReadOnlySpan<char> span = utility.AsSpan();
            bool important = false;

            if (span[0] == '!')
            {
                important = true;
                span = span.Slice(1);
                if (span.Length < 13) return null;
            }

            if (span[0] != 'o' || !span.StartsWith("overflow-"))
                return null;

            ReadOnlySpan<char> suffix = span.Slice(9);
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
                    return string.Concat("overflow: ", replaced, importantSuffix);
                }
                
                return string.Concat("overflow: ", inner, importantSuffix);
            }

            return suffix switch
            {
                "hidden"       => important ? "overflow: hidden !important;" : "overflow: hidden;",
                "visible"      => important ? "overflow: visible !important;" : "overflow: visible;",
                "scroll"       => important ? "overflow: scroll !important;" : "overflow: scroll;",
                "auto"         => important ? "overflow: auto !important;" : "overflow: auto;",
                "clip"         => important ? "overflow: clip !important;" : "overflow: clip;",
                "x-hidden"     => important ? "overflow-x: hidden !important;" : "overflow-x: hidden;",
                "y-hidden"     => important ? "overflow-y: hidden !important;" : "overflow-y: hidden;",
                "x-visible"    => important ? "overflow-x: visible !important;" : "overflow-x: visible;",
                "y-visible"    => important ? "overflow-y: visible !important;" : "overflow-y: visible;",
                "x-scroll"     => important ? "overflow-x: scroll !important;" : "overflow-x: scroll;",
                "y-scroll"     => important ? "overflow-y: scroll !important;" : "overflow-y: scroll;",
                "x-auto"       => important ? "overflow-x: auto !important;" : "overflow-x: auto;",
                "y-auto"       => important ? "overflow-y: auto !important;" : "overflow-y: auto;",
                "x-clip"       => important ? "overflow-x: clip !important;" : "overflow-x: clip;",
                "y-clip"       => important ? "overflow-y: clip !important;" : "overflow-y: clip;",
                _ => null
            };
        }
    }
}
