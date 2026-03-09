using System;

namespace Tailbox.Compiler.Plugins
{
    public sealed class FontSizePlugin : ICompilerPlugin
    {
        public string Name => "fontSize";

        public string Parse(string utility)
        {
            if (string.IsNullOrEmpty(utility) || utility.Length < 6) return null;

            ReadOnlySpan<char> span = utility.AsSpan();
            bool important = false;

            if (span[0] == '!')
            {
                important = true;
                span = span.Slice(1);
                if (span.Length < 6) return null;
            }

            if (!span.StartsWith("text-")) return null;

            ReadOnlySpan<char> rawValue = span.Slice(5);
            ReadOnlySpan<char> baseValue;
            ReadOnlySpan<char> modifier = default;

            int slashIndex = rawValue.IndexOf('/');

            if (slashIndex != -1)
            {
                int bracketEscape = rawValue.LastIndexOf("]/");
                if (bracketEscape != -1)
                {
                    baseValue = rawValue.Slice(0, bracketEscape + 1);
                    modifier = rawValue.Slice(bracketEscape + 2);
                }
                else
                {
                    baseValue = rawValue.Slice(0, slashIndex);
                    modifier = rawValue.Slice(slashIndex + 1);
                }
            }
            else
            {
                baseValue = rawValue;
            }

            string fontSize = null;
            string lineHeight = null;
            string letterSpacing = null;
            string fontWeight = null;

            string baseValueStr = baseValue.ToString();
            if (DefaultTheme.FontSize.TryGetValue(baseValueStr, out var themeValue))
            {
                fontSize = themeValue.Size;
                lineHeight = themeValue.LineHeight;
                letterSpacing = themeValue.LetterSpacing;
                fontWeight = themeValue.FontWeight;
            }
            else if (baseValue.Length >= 2 && baseValue[0] == '[' && baseValue[baseValue.Length - 1] == ']')
            {
                ReadOnlySpan<char> inner = baseValue.Slice(1, baseValue.Length - 2);
                if (inner.Contains('_'))
                {
                    Span<char> replaced = stackalloc char[inner.Length];
                    for (int i = 0; i < inner.Length; i++)
                    {
                        replaced[i] = inner[i] == '_' ? ' ' : inner[i];
                    }
                    fontSize = replaced.ToString();
                }
                else
                {
                    fontSize = inner.ToString();
                }
            }

            if (string.IsNullOrEmpty(fontSize)) return null;

            if (modifier.Length > 0)
            {
                string modStr = modifier.ToString();
                if (DefaultTheme.LineHeight.TryGetValue(modStr, out var lhTheme))
                {
                    lineHeight = lhTheme;
                }
                else if (modifier.Length >= 2 && modifier[0] == '[' && modifier[modifier.Length - 1] == ']')
                {
                    ReadOnlySpan<char> inner = modifier.Slice(1, modifier.Length - 2);
                    if (inner.Contains('_'))
                    {
                        Span<char> replaced = stackalloc char[inner.Length];
                        for (int i = 0; i < inner.Length; i++)
                        {
                            replaced[i] = inner[i] == '_' ? ' ' : inner[i];
                        }
                        lineHeight = replaced.ToString();
                    }
                    else
                    {
                        lineHeight = inner.ToString();
                    }
                }
                else
                {
                    lineHeight = modStr; 
                }
            }

            string importantSuffix = important ? " !important" : "";

            string result = string.Concat("font-size: ", fontSize, importantSuffix, ";");

            if (!string.IsNullOrEmpty(lineHeight))
                result = string.Concat(result, " line-height: ", lineHeight, importantSuffix, ";");
            
            if (!string.IsNullOrEmpty(letterSpacing))
                result = string.Concat(result, " letter-spacing: ", letterSpacing, importantSuffix, ";");
            
            if (!string.IsNullOrEmpty(fontWeight))
                result = string.Concat(result, " font-weight: ", fontWeight, importantSuffix, ";");

            return result;
        }
    }
}
