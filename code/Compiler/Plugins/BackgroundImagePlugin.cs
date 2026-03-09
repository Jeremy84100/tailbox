using System;

namespace Tailbox.Compiler.Plugins
{
    public sealed class BackgroundImagePlugin : ICompilerPlugin
    {
        public string Name => "backgroundImage";

        public string Parse(string utility)
        {
            if (string.IsNullOrEmpty(utility) || utility.Length < 6)
                return null;

            ReadOnlySpan<char> span = utility.AsSpan();
            bool important = false;

            if (span[0] == '!')
            {
                important = true;
                span = span.Slice(1);
                if (span.Length < 6) return null;
            }

            if (span[0] != 'b' || !span.StartsWith("bg-"))
                return null;

            ReadOnlySpan<char> suffix = span.Slice(3);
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
                    return string.Concat("background-image: ", replaced, importantSuffix);
                }
                
                return string.Concat("background-image: ", inner, importantSuffix);
            }

            return suffix switch
            {
                "none" => important ? "background-image: none !important;" : "background-image: none;",
                "gradient-to-t" => important ? "background-image: linear-gradient(to top, var(--tw-gradient-stops)) !important;" : "background-image: linear-gradient(to top, var(--tw-gradient-stops));",
                "gradient-to-tr" => important ? "background-image: linear-gradient(to top right, var(--tw-gradient-stops)) !important;" : "background-image: linear-gradient(to top right, var(--tw-gradient-stops));",
                "gradient-to-r" => important ? "background-image: linear-gradient(to right, var(--tw-gradient-stops)) !important;" : "background-image: linear-gradient(to right, var(--tw-gradient-stops));",
                "gradient-to-br" => important ? "background-image: linear-gradient(to bottom right, var(--tw-gradient-stops)) !important;" : "background-image: linear-gradient(to bottom right, var(--tw-gradient-stops));",
                "gradient-to-b" => important ? "background-image: linear-gradient(to bottom, var(--tw-gradient-stops)) !important;" : "background-image: linear-gradient(to bottom, var(--tw-gradient-stops));",
                "gradient-to-bl" => important ? "background-image: linear-gradient(to bottom left, var(--tw-gradient-stops)) !important;" : "background-image: linear-gradient(to bottom left, var(--tw-gradient-stops));",
                "gradient-to-l" => important ? "background-image: linear-gradient(to left, var(--tw-gradient-stops)) !important;" : "background-image: linear-gradient(to left, var(--tw-gradient-stops));",
                "gradient-to-tl" => important ? "background-image: linear-gradient(to top left, var(--tw-gradient-stops)) !important;" : "background-image: linear-gradient(to top left, var(--tw-gradient-stops));",
                _ => null
            };
        }
    }
}
