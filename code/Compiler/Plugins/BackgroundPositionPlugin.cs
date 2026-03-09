using System;

namespace Tailbox.Compiler.Plugins
{
    public sealed class BackgroundPositionPlugin : ICompilerPlugin
    {
        public string Name => "backgroundPosition";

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
                
                if (inner.StartsWith("position:"))
                {
                    ReadOnlySpan<char> valueInner = inner.Slice(9);

                    if (valueInner.Contains('_'))
                    {
                        Span<char> replaced = stackalloc char[valueInner.Length];
                        for (int i = 0; i < valueInner.Length; i++)
                        {
                            replaced[i] = valueInner[i] == '_' ? ' ' : valueInner[i];
                        }
                        return string.Concat("background-position: ", replaced, importantSuffix);
                    }
                    return string.Concat("background-position: ", valueInner, importantSuffix);
                }
                
                return null;
            }

            return suffix switch
            {
                "bottom" => important ? "background-position: bottom !important;" : "background-position: bottom;",
                "center" => important ? "background-position: center !important;" : "background-position: center;",
                "left" => important ? "background-position: left !important;" : "background-position: left;",
                "left-bottom" => important ? "background-position: left bottom !important;" : "background-position: left bottom;",
                "left-top" => important ? "background-position: left top !important;" : "background-position: left top;",
                "right" => important ? "background-position: right !important;" : "background-position: right;",
                "right-bottom" => important ? "background-position: right bottom !important;" : "background-position: right bottom;",
                "right-top" => important ? "background-position: right top !important;" : "background-position: right top;",
                "top" => important ? "background-position: top !important;" : "background-position: top;",
                _ => null
            };
        }
    }
}
