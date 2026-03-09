using System.Collections.Generic;

namespace Tailbox.Compiler.Plugins
{
    public sealed class MarginPlugin : UtilityPlugin
    {
        public override string Name => "margin";

        private static readonly Dictionary<string, string[]> _config = new()
        {
            { "m",  new[] { "margin" } },
            { "mx", new[] { "margin-left", "margin-right" } },
            { "my", new[] { "margin-top", "margin-bottom" } },
            { "mt", new[] { "margin-top" } },
            { "mr", new[] { "margin-right" } },
            { "mb", new[] { "margin-bottom" } },
            { "ml", new[] { "margin-left" } }
        };
        protected override Dictionary<string, string[]> Config => _config;

        protected override bool SupportsNegativeValue => true;
        
        private static readonly Dictionary<string, string> _theme = InitializeTheme();

        private static Dictionary<string, string> InitializeTheme()
        {
            var dict = new Dictionary<string, string>(DefaultTheme.Spacing);
            dict["auto"] = "auto";
            return dict;
        }

        protected override Dictionary<string, string> Theme => _theme;

        public override string Parse(string className)
        {
            if (string.IsNullOrEmpty(className) || className.Length < 3) return null;

            char first = className[0];

            if (first != 'm' && first != '-' && first != '!') return null;

            return base.Parse(className);
        }
    }
}

