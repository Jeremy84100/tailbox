using System.Collections.Generic;

namespace Tailbox.Compiler.Plugins
{
    public class BorderWidthPlugin : UtilityPlugin
    {
        public override string Name => "borderWidth";

        private static readonly Dictionary<string, string[]> _config = new()
        {
            { "border", new[] { "border-width" } },
            { "border-x", new[] { "border-left-width", "border-right-width" } },
            { "border-y", new[] { "border-top-width", "border-bottom-width" } },
            { "border-t", new[] { "border-top-width" } },
            { "border-r", new[] { "border-right-width" } },
            { "border-b", new[] { "border-bottom-width" } },
            { "border-l", new[] { "border-left-width" } }
        };
        protected override Dictionary<string, string[]> Config => _config;

        private static readonly Dictionary<string, string> _theme = new()
        {
            { "DEFAULT", "1px" },
            { "0", "0px" },
            { "2", "2px" },
            { "4", "4px" },
            { "8", "8px" }
        };

        protected override Dictionary<string, string> Theme => _theme;

        public override string Parse(string className)
        {
            if (string.IsNullOrEmpty(className) || className.Length < 6) return null;

            char first = className[0];

            if (first != 'b' && first != '!') return null;

            return base.Parse(className);
        }
    }
}

