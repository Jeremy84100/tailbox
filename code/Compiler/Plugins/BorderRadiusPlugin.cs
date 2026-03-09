using System.Collections.Generic;

namespace Tailbox.Compiler.Plugins
{
    public class BorderRadiusPlugin : UtilityPlugin
    {
        public override string Name => "borderRadius";

        private static readonly Dictionary<string, string[]> _config = new()
        {
            { "rounded", new[] { "border-radius" } },
            { "rounded-t", new[] { "border-top-left-radius", "border-top-right-radius" } },
            { "rounded-r", new[] { "border-top-right-radius", "border-bottom-right-radius" } },
            { "rounded-b", new[] { "border-bottom-right-radius", "border-bottom-left-radius" } },
            { "rounded-l", new[] { "border-top-left-radius", "border-bottom-left-radius" } },
            { "rounded-tl", new[] { "border-top-left-radius" } },
            { "rounded-tr", new[] { "border-top-right-radius" } },
            { "rounded-br", new[] { "border-bottom-right-radius" } },
            { "rounded-bl", new[] { "border-bottom-left-radius" } }
        };

        protected override Dictionary<string, string[]> Config => _config;

        protected override Dictionary<string, string> Theme => DefaultTheme.BorderRadius;

        public override string Parse(string className)
        {
            if (string.IsNullOrEmpty(className) || className.Length < 7) return null;

            char first = className[0];

            if (first != 'r' && first != '!') return null;

            return base.Parse(className);
        }
    }
}
