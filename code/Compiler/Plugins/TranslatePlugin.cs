using System.Collections.Generic;

namespace Tailbox.Compiler.Plugins
{
    public class TranslatePlugin : UtilityPlugin
    {
        public override string Name => "translate";

        private static readonly Dictionary<string, string> _theme = new(DefaultTheme.Spacing)
        {
            { "1/2", "50%" },
            { "1/3", "33.333333%" },
            { "2/3", "66.666667%" },
            { "1/4", "25%" },
            { "2/4", "50%" },
            { "3/4", "75%" },
            { "full", "100%" }
        };

        protected override Dictionary<string, string> Theme => _theme;
        protected override bool SupportsNegativeValue => true;

        public override string Parse(string utility)
        {
            if (string.IsNullOrEmpty(utility) || utility.Length < 12) return null;

            ReadOnlySpan<char> span = utility.AsSpan();
            bool important = false;
            
            if (span[0] == '!')
            {
                important = true;
                span = span.Slice(1);
            }

            bool negative = false;
            if (span.Length > 0 && span[0] == '-')
            {
                negative = true;
                span = span.Slice(1);
            }

            if (span.Length < 12 || !span.StartsWith("translate-")) return null;

            char axis = span[10]; // 'x' or 'y'
            if ((axis != 'x' && axis != 'y') || span[11] != '-') return null;

            ReadOnlySpan<char> suffix = span.Slice(12);
            string value = ResolveValue(suffix);
            if (string.IsNullOrEmpty(value)) return null;

            string importantSuffix = important ? ") !important;" : ");";
            string axisStr = axis == 'x' ? "X(" : "Y(";
            string prefixStr = negative ? string.Concat("transform: translate", axisStr, "-") : string.Concat("transform: translate", axisStr);

            return string.Concat(prefixStr, value, importantSuffix);
        }
    }
}
