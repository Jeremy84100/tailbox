using System.Collections.Generic;

namespace Tailbox.Compiler.Plugins
{
    public sealed class LineHeightPlugin : UtilityPlugin
    {
        public override string Name => "lineHeight";

        private static readonly Dictionary<string, string[]> _config = new()
        {
            { "leading", new[] { "line-height" } }
        };
        protected override Dictionary<string, string[]> Config => _config;

        protected override Dictionary<string, string> Theme => DefaultTheme.LineHeight;

        public override string Parse(string className)
        {
            if (string.IsNullOrEmpty(className) || className.Length < 9) return null;

            char first = className[0];

            if (first != 'l' && first != '!') return null;

            return base.Parse(className);
        }
    }
}

