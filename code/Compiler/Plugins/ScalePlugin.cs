using System;
using System.Collections.Generic;

namespace Tailbox.Compiler.Plugins
{
    public sealed class ScalePlugin : ICompilerPlugin
    {
        public string Name => "scale";

        private static readonly Dictionary<string, string> _theme = new()
        {
            { "0", "0" },
            { "50", "0.5" },
            { "75", "0.75" },
            { "90", "0.9" },
            { "95", "0.95" },
            { "100", "1" },
            { "105", "1.05" },
            { "110", "1.1" },
            { "125", "1.25" },
            { "150", "1.5" }
        };

        public string Parse(string utility)
        {
            if (string.IsNullOrEmpty(utility) || utility.Length < 7) 
                return null;

            ReadOnlySpan<char> span = utility.AsSpan();
            bool important = false;

            if (span[0] == '!')
            {
                important = true;
                span = span.Slice(1);
                if (span.Length < 7) return null;
            }

            bool negative = false;
            if (span[0] == '-')
            {
                negative = true;
                span = span.Slice(1);
                if (span.Length < 6) return null;
            }

            char first = span[0];
            if (first != 's' || !span.StartsWith("scale-"))
                return null;

            string property;
            ReadOnlySpan<char> key;

            if (span.StartsWith("scale-x-"))
            {
                property = negative ? "transform: scaleX(-" : "transform: scaleX(";
                key = span.Slice(8);
            }
            else if (span.StartsWith("scale-y-"))
            {
                property = negative ? "transform: scaleY(-" : "transform: scaleY(";
                key = span.Slice(8);
            }
            else
            {
                property = negative ? "transform: scale(-" : "transform: scale(";
                key = span.Slice(6);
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
