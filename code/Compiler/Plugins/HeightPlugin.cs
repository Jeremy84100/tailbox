using System.Collections.Generic;

namespace Tailbox.Compiler.Plugins
{
    public sealed class HeightPlugin : UtilityPlugin
    {
        public override string Name => "height";

        private static readonly Dictionary<string, string[]> _config = new()

        {
            { "h", new[] { "height" } }
        };
        protected override Dictionary<string, string[]> Config => _config;

        private static readonly Dictionary<string, string> _theme = InitializeTheme();

        private static Dictionary<string, string> InitializeTheme()
        {
            var dict = new Dictionary<string, string>(DefaultTheme.Spacing);
            dict["auto"] = "auto";
            dict["full"] = "100%";
            dict["screen"] = "100vh";
            return dict;
        }

        protected override Dictionary<string, string> Theme => _theme;

        public override string Parse(string className)
        {
            if (string.IsNullOrEmpty(className) || className.Length < 3) return null;

            char first = className[0];

            if (first != 'h' && first != '!') return null;

            return base.Parse(className);
        }
    }
}

