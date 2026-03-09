using System.Collections.Generic;

namespace Tailbox.Compiler.Plugins
{
    public sealed class SkewPlugin : ICompilerPlugin
    {
        public string Name => "skew";

        private static readonly Dictionary<string, string> _theme = DefaultTheme.Skew;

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

            bool negative = false;
            if (span[0] == '-')
            {
                negative = true;
                span = span.Slice(1);
                if (span.Length < 7) return null;
            }

            char first = span[0];
            if (first != 's' || !span.StartsWith("skew-"))
                return null;

            string property;
            ReadOnlySpan<char> key;

            if (span.StartsWith("skew-x-"))
            {
                property = negative ? "transform: skewX(-" : "transform: skewX(";
                key = span.Slice(7);
            }
            else if (span.StartsWith("skew-y-"))
            {
                property = negative ? "transform: skewY(-" : "transform: skewY(";
                key = span.Slice(7);
            }
            else
            {
                return null;
            }

            string importantSuffix = important ? ") !important;" : ");";

            if (_theme.TryGetValue(key.ToString(), out string value))
            {
                return string.Concat(property, value, importantSuffix);
            }

            if (key.Length >= 2 && key[0] == '[' && key[key.Length - 1] == ']')
            {
                ReadOnlySpan<char> arbitrary = key.Slice(1, key.Length - 2);

                if (arbitrary.Contains('_'))
                {
                    Span<char> replaced = stackalloc char[arbitrary.Length];
                    for (int i = 0; i < arbitrary.Length; i++)
                    {
                        replaced[i] = arbitrary[i] == '_' ? ' ' : arbitrary[i];
                    }
                    return string.Concat(property, replaced, importantSuffix);
                }

                return string.Concat(property, arbitrary, importantSuffix);
            }

            return null;
        }
    }
}
