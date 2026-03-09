using System;

namespace Tailbox.Compiler.Plugins
{
    public sealed class AlignContentPlugin : ICompilerPlugin
    {
        public string Name => "alignContent";

        public string Parse(string utility)
        {
            if (string.IsNullOrEmpty(utility) || utility.Length < 11) 
                return null;

            ReadOnlySpan<char> span = utility.AsSpan();
            bool important = false;

            if (span[0] == '!')
            {
                important = true;
                span = span.Slice(1);
                if (span.Length < 11) return null;
            }

            if (span[0] != 'c' || !span.StartsWith("content-"))
                return null;

            ReadOnlySpan<char> suffix = span.Slice(8);

            if (suffix.Length >= 2 && suffix[0] == '[' && suffix[suffix.Length - 1] == ']')
            {
                ReadOnlySpan<char> inner = suffix.Slice(1, suffix.Length - 2);
                string importantSuffix = important ? " !important;" : ";";

                if (inner.Contains('_'))
                {
                    Span<char> replaced = stackalloc char[inner.Length];
                    for (int i = 0; i < inner.Length; i++)
                    {
                        replaced[i] = inner[i] == '_' ? ' ' : inner[i];
                    }
                    return string.Concat("align-content: ", replaced, importantSuffix);
                }
                
                return string.Concat("align-content: ", inner, importantSuffix);
            }

            return suffix switch
            {
                "center" => important ? "align-content: center !important;" : "align-content: center;",
                "start" => important ? "align-content: flex-start !important;" : "align-content: flex-start;",
                "end" => important ? "align-content: flex-end !important;" : "align-content: flex-end;",
                "between" => important ? "align-content: space-between !important;" : "align-content: space-between;",
                "around" => important ? "align-content: space-around !important;" : "align-content: space-around;",
                "evenly" => important ? "align-content: space-evenly !important;" : "align-content: space-evenly;",
                "baseline" => important ? "align-content: baseline !important;" : "align-content: baseline;",
                "stretch" => important ? "align-content: stretch !important;" : "align-content: stretch;",
                _ => null
            };
        }
    }
}
