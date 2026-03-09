using System;

namespace Tailbox.Compiler.Plugins
{
    public sealed class JustifyContentPlugin : ICompilerPlugin
    {
        public string Name => "justifyContent";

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

            if (span[0] != 'j' || !span.StartsWith("justify-"))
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
                    return string.Concat("justify-content: ", replaced, importantSuffix);
                }
                
                return string.Concat("justify-content: ", inner, importantSuffix);
            }

            return suffix switch
            {
                "start"    => important ? "justify-content: flex-start !important;" : "justify-content: flex-start;",
                "end"      => important ? "justify-content: flex-end !important;" : "justify-content: flex-end;",
                "center"   => important ? "justify-content: center !important;" : "justify-content: center;",
                "between"  => important ? "justify-content: space-between !important;" : "justify-content: space-between;",
                "around"   => important ? "justify-content: space-around !important;" : "justify-content: space-around;",
                "stretch"  => important ? "justify-content: stretch !important;" : "justify-content: stretch;",
                "baseline" => important ? "justify-content: baseline !important;" : "justify-content: baseline;",
                _ => null
            };
        }
    }
}
