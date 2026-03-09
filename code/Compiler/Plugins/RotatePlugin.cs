using System;
using System.Collections.Generic;

namespace Tailbox.Compiler.Plugins
{
    public sealed class RotatePlugin : ICompilerPlugin
    {
        public string Name => "rotate";

        private static readonly Dictionary<string, string> _theme = new()
        {
            { "0", "0deg" },
            { "1", "1deg" },
            { "2", "2deg" },
            { "3", "3deg" },
            { "6", "6deg" },
            { "12", "12deg" },
            { "45", "45deg" },
            { "90", "90deg" },
            { "180", "180deg" }
        };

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
            if (first != 'r' || !span.StartsWith("rotate-"))
                return null;

            ReadOnlySpan<char> suffix = span.Slice(7);

            string prefix = negative ? "transform: rotate(-" : "transform: rotate(";
            string importantSuffix = important ? ") !important;" : ");";

            if (_theme.TryGetValue(suffix.ToString(), out string value))
            {
                return string.Concat(prefix, value, importantSuffix);
            }

            if (suffix.Length >= 2 && suffix[0] == '[' && suffix[suffix.Length - 1] == ']')
            {
                ReadOnlySpan<char> arbitrary = suffix.Slice(1, suffix.Length - 2);

                if (arbitrary.Contains('_'))
                {
                    Span<char> replaced = stackalloc char[arbitrary.Length];
                    for (int i = 0; i < arbitrary.Length; i++)
                    {
                        replaced[i] = arbitrary[i] == '_' ? ' ' : arbitrary[i];
                    }
                    return string.Concat(prefix, replaced, importantSuffix);
                }

                return string.Concat(prefix, arbitrary, importantSuffix);
            }

            return null;
        }
    }
}
