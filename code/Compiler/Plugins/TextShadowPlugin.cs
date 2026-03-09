using System.Collections.Generic;

namespace Tailbox.Compiler.Plugins
{
    public sealed class TextShadowPlugin : ICompilerPlugin
    {
        public string Name => "textShadow";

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

            if (span[0] != 't' || !span.StartsWith("text-shadow"))
                return null;

            ReadOnlySpan<char> keySpan = span.Length == 11 ? "DEFAULT".AsSpan() : span.Slice(12);
            string importantSuffix = important ? " !important;" : ";";

            if (DefaultTheme.BoxShadow.TryGetValue(keySpan.ToString(), out string val))
            {
                return string.Concat("text-shadow: ", val, importantSuffix);
            }

            if (keySpan.Length >= 2 && keySpan[0] == '[' && keySpan[keySpan.Length - 1] == ']')
            {
                ReadOnlySpan<char> inner = keySpan.Slice(1, keySpan.Length - 2);

                if (inner.Contains('_'))
                {
                    Span<char> replaced = stackalloc char[inner.Length];
                    for (int i = 0; i < inner.Length; i++)
                    {
                        replaced[i] = inner[i] == '_' ? ' ' : inner[i];
                    }
                    return string.Concat("text-shadow: ", replaced, importantSuffix);
                }
                
                return string.Concat("text-shadow: ", inner, importantSuffix);
            }

            return null;
        }
    }
}
