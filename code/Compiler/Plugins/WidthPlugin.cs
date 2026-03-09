using System.Collections.Generic;

namespace Tailbox.Compiler.Plugins
{
    public class WidthPlugin : UtilityPlugin
    {
        public override string Name => "width";

        private static readonly Dictionary<string, string[]> _config = new()
        {
            { "w", new[] { "width" } }
        };

        private static readonly Dictionary<string, string> _theme = new(DefaultTheme.Spacing)
        {
            { "auto", "auto" },
            { "full", "100%" },
            { "screen", "100vw" },
            { "min", "min-content" },
            { "max", "max-content" },
            { "fit", "fit-content" }
        };

        protected override Dictionary<string, string[]> Config => _config;
        protected override Dictionary<string, string> Theme => _theme;

        public override string Parse(string className)
        {
            if (string.IsNullOrEmpty(className) || className.Length < 3) return null;
            
            char first = className[0];
            if (first != 'w' && first != '!') return null;

            return base.Parse(className);
        }
    }
}
