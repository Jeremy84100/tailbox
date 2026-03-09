using System;

namespace Tailbox.Compiler.Plugins
{
    public sealed class BackgroundSizePlugin : ICompilerPlugin
    {
        public string Name => "backgroundSize";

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

            if (span[0] != 'b' || !span.StartsWith("bg-"))
                return null;

            ReadOnlySpan<char> suffix = span.Slice(3);
            string importantSuffix = important ? " !important;" : ";";

            if (suffix.Length >= 2 && suffix[0] == '[' && suffix[suffix.Length - 1] == ']')
            {
                ReadOnlySpan<char> inner = suffix.Slice(1, suffix.Length - 2);
                
                if (inner.StartsWith("length:") || inner.StartsWith("size:"))
                {
                    ReadOnlySpan<char> valueInner = inner.Slice(inner.IndexOf(':') + 1);

                    if (valueInner.Contains('_'))
                    {
                        Span<char> replaced = stackalloc char[valueInner.Length];
                        for (int i = 0; i < valueInner.Length; i++)
                        {
                            replaced[i] = valueInner[i] == '_' ? ' ' : valueInner[i];
                        }
                        return string.Concat("background-size: ", replaced, importantSuffix);
                    }
                    return string.Concat("background-size: ", valueInner, importantSuffix);
                }
                
                return null;
            }

            return suffix switch
            {
                "auto" => important ? "background-size: auto !important;" : "background-size: auto;",
                "cover" => important ? "background-size: cover !important;" : "background-size: cover;",
                "contain" => important ? "background-size: contain !important;" : "background-size: contain;",
                _ => null
            };
        }
    }
}
