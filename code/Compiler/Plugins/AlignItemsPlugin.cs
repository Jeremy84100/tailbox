using System;

namespace Tailbox.Compiler.Plugins
{
    public sealed class AlignItemsPlugin : ICompilerPlugin
    {
        public string Name => "alignItems";

        public string Parse(string utility)
        {
            if (string.IsNullOrEmpty(utility) || utility.Length < 9)
                return null;

            ReadOnlySpan<char> span = utility.AsSpan();
            bool important = false;

            if (span[0] == '!')
            {
                important = true;
                span = span.Slice(1);
                if (span.Length < 9) return null;
            }

            if (span[0] != 'i' || !span.StartsWith("items-"))
                return null;

            ReadOnlySpan<char> suffix = span.Slice(6);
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
                    return string.Concat("align-items: ", replaced, importantSuffix);
                }
                
                return string.Concat("align-items: ", inner, importantSuffix);
            }

            return suffix switch
            {
                "start" => important ? "align-items: flex-start !important;" : "align-items: flex-start;",
                "end" => important ? "align-items: flex-end !important;" : "align-items: flex-end;",
                "center" => important ? "align-items: center !important;" : "align-items: center;",
                "baseline" => important ? "align-items: baseline !important;" : "align-items: baseline;",
                "stretch" => important ? "align-items: stretch !important;" : "align-items: stretch;",
                _ => null
            };
        }
    }
}
