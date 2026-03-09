using System;

namespace Tailbox.Compiler.Plugins
{
    public sealed class AlignSelfPlugin : ICompilerPlugin
    {
        public string Name => "alignSelf";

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

            if (span[0] != 's' || !span.StartsWith("self-"))
                return null;

            ReadOnlySpan<char> suffix = span.Slice(5);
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
                    return string.Concat("align-self: ", replaced, importantSuffix);
                }
                
                return string.Concat("align-self: ", inner, importantSuffix);
            }

            return suffix switch
            {
                "auto" => important ? "align-self: auto !important;" : "align-self: auto;",
                "start" => important ? "align-self: flex-start !important;" : "align-self: flex-start;",
                "end" => important ? "align-self: flex-end !important;" : "align-self: flex-end;",
                "center" => important ? "align-self: center !important;" : "align-self: center;",
                "stretch" => important ? "align-self: stretch !important;" : "align-self: stretch;",
                "baseline" => important ? "align-self: baseline !important;" : "align-self: baseline;",
                _ => null
            };
        }
    }
}
