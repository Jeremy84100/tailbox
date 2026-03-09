using System.Collections.Generic;

namespace Tailbox.Compiler.Plugins
{
    public sealed class MaxHeightPlugin : UtilityPlugin
    {
        public override string Name => "maxHeight";

        private static readonly Dictionary<string, string[]> _config = new()
        {
            { "max-h", new[] { "max-height" } }
        };
        protected override Dictionary<string, string[]> Config => _config;

        private static readonly Dictionary<string, string> _theme = InitializeTheme();

        private static Dictionary<string, string> InitializeTheme()
        {
            var dict = new Dictionary<string, string>(DefaultTheme.Spacing);
            dict["0"] = "0px";
            dict["full"] = "100%";
            dict["screen"] = "100vh";
            return dict;
        }

        protected override Dictionary<string, string> Theme => _theme;

        public override string Parse(string className)
        {
            if (string.IsNullOrEmpty(className) || className.Length < 7) return null;

            char first = className[0];

            if (first != 'm' && first != '!') return null;

            return base.Parse(className);
        }
    }
}

