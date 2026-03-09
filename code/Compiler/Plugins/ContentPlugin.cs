namespace Tailbox.Compiler.Plugins
{
    public sealed class ContentPlugin : ICompilerPlugin
    {
        public string Name => "content";

        public string Parse(string utility)
        {
            if (string.IsNullOrEmpty(utility) || utility.Length < 12)
                return null;

            ReadOnlySpan<char> span = utility.AsSpan();
            bool important = false;

            if (span[0] == '!')
            {
                important = true;
                span = span.Slice(1);
                if (span.Length < 12) return null;
            }

            if (span[0] != 'c' || !span.StartsWith("content-"))
                return null;

            ReadOnlySpan<char> suffix = span.Slice(8);

            if (suffix.SequenceEqual("none"))
            {
                return important ? "content: none !important;" : "content: none;";
            }

            if (suffix.Length >= 4 && suffix[0] == '[' && suffix[suffix.Length - 1] == ']')
            {
                char quote1 = suffix[1];
                char quote2 = suffix[suffix.Length - 2];

                if ((quote1 == '\'' && quote2 == '\'') || (quote1 == '"' && quote2 == '"'))
                {
                    ReadOnlySpan<char> inner = suffix.Slice(2, suffix.Length - 4);
                    string importantSuffix = important ? "\" !important;" : "\";";

                    if (inner.Contains('_'))
                    {
                        Span<char> replaced = stackalloc char[inner.Length];
                        for (int i = 0; i < inner.Length; i++)
                        {
                            replaced[i] = inner[i] == '_' ? ' ' : inner[i];
                        }
                        return string.Concat("content: \"", replaced, importantSuffix);
                    }

                    return string.Concat("content: \"", inner, importantSuffix);
                }
            }

            return null;
        }
    }
}
