using System.Collections.Generic;

namespace Tailbox.Compiler.Plugins
{
    public class TextStrokePlugin : UtilityPlugin
    {
        protected override bool IsColorProperty => true;
        protected override Dictionary<string, string> Theme => DefaultTheme.Colors;

        public override string Name => "textStroke";

        private static readonly Dictionary<string, string[]> _config = new()
        {
            { "text-stroke", new[] { "text-stroke-color" } }
        };

        protected override Dictionary<string, string[]> Config => _config;

        public override string Parse(string utility)
        {
            if (string.IsNullOrEmpty(utility) || utility.Length < 13) 
                return null;
            
            ReadOnlySpan<char> span = utility.AsSpan();
            bool important = false;

            if (span[0] == '!')
            {
                important = true;
                span = span.Slice(1);
                if (span.Length < 13) return null;
            }

            if (span[0] != 't' || !span.StartsWith("text-stroke-"))
                return null;

            ReadOnlySpan<char> suffix = span.Slice(12);
            string importantSuffix = important ? " !important;" : ";";

            // 1. Handle width first (check against BorderWidth theme)
            string rawValueStr = suffix.ToString();
            if (DefaultTheme.BorderWidth.TryGetValue(rawValueStr, out string widthVal))
                return string.Concat("text-stroke-width: ", widthVal, importantSuffix);

            if (suffix.Length >= 4 && suffix[0] == '[' && suffix[suffix.Length - 1] == ']')
            {
                ReadOnlySpan<char> inner = suffix.Slice(1, suffix.Length - 2);
                bool validUnit = inner.IndexOf("px") != -1 || inner.IndexOf("%") != -1 || inner.IndexOf("em") != -1 || inner.IndexOf("rem") != -1;
                
                if (validUnit)
                {
                    if (inner.Contains('_'))
                    {
                        Span<char> replaced = stackalloc char[inner.Length];
                        for (int i = 0; i < inner.Length; i++)
                        {
                            replaced[i] = inner[i] == '_' ? ' ' : inner[i];
                        }
                        return string.Concat("text-stroke-width: ", replaced, importantSuffix);
                    }
                    return string.Concat("text-stroke-width: ", inner, importantSuffix);
                }
            }

            return base.Parse(utility);
        }
    }
}

