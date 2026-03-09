using System.Collections.Generic;

namespace Tailbox.Compiler.Plugins
{
    public sealed class FlexDirectionPlugin : UtilityPlugin
    {
        public override string Name => "flexDirection";

        private static readonly Dictionary<string, string[]> _config = new()
        {
            { "flex", new[] { "flex-direction" } }
        };
        protected override Dictionary<string, string[]> Config => _config;

        private static readonly Dictionary<string, string> _theme = new()
        {
            { "row", "row" },
            { "row-reverse", "row-reverse" },
            { "col", "column" },
            { "col-reverse", "column-reverse" }
        };
        protected override Dictionary<string, string> Theme => _theme;

        public override string Parse(string className)
        {
            if (string.IsNullOrEmpty(className) || className.Length < 8) return null;

            char first = className[0];

            if (first != 'f' && first != '!') return null;
            
            // Prevent picking up `flex-1`, `flex-2`, etc. which belong to FlexPlugin
            if (char.IsDigit(className[className.Length - 1])) return null;

            return base.Parse(className);
        }
    }
}

