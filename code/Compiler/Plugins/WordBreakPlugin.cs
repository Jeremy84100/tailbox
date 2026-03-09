using System;

namespace Tailbox.Compiler.Plugins
{
    public sealed class WordBreakPlugin : ICompilerPlugin
    {
        public string Name => "wordBreak";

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

            if (span[0] != 'b' || !span.StartsWith("break-"))
                return null;

            ReadOnlySpan<char> suffix = span.Slice(6);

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
                    return string.Concat("word-break: ", replaced, importantSuffix);
                }
                
                return string.Concat("word-break: ", inner, importantSuffix);
            }

            return suffix switch
            {
                "normal" => important ? "word-break: normal !important;" : "word-break: normal;",
                "all" => important ? "word-break: break-all !important;" : "word-break: break-all;",
                "keep" => important ? "word-break: keep-all !important;" : "word-break: keep-all;",
                _ => null
            };
        }
    }
}
