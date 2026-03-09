using System.Collections.Generic;

namespace Tailbox.Compiler.Plugins
{
    public class BorderColorPlugin : UtilityPlugin
    {
        protected override bool IsColorProperty => true;
        protected override Dictionary<string, string> Theme => DefaultTheme.Colors;
        
        public override string Name => "borderColor";

        private static readonly Dictionary<string, string[]> _config = new()
        {
            { "border-x", new[] { "border-left-color", "border-right-color" } },
            { "border-y", new[] { "border-top-color", "border-bottom-color" } },
            { "border-t", new[] { "border-top-color" } },
            { "border-r", new[] { "border-right-color" } },
            { "border-b", new[] { "border-bottom-color" } },
            { "border-l", new[] { "border-left-color" } },
            { "border", new[] { "border-color" } }
        };

        protected override Dictionary<string, string[]> Config => _config;

        public override string Parse(string className)
        {
            if (string.IsNullOrEmpty(className) || className.Length < 6) return null;

            char first = className[0];

            if (first != 'b' && first != '!') return null;

            return base.Parse(className);
        }
    }
}
