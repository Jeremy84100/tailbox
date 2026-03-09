using System.Collections.Generic;

namespace Tailbox.Compiler.Plugins
{
    public class WordSpacingPlugin : UtilityPlugin
    {
        public override string Name => "wordSpacing";

        private static readonly Dictionary<string, string[]> _config = new()

        {
            { "word-spacing", new[] { "word-spacing" } }
        };
        protected override Dictionary<string, string[]> Config => _config;

        protected override Dictionary<string, string> Theme => DefaultTheme.Spacing;

        public override string Parse(string className)
        {
            if (string.IsNullOrEmpty(className) || className.Length < 14) return null;
            char first = className[0];
            if (first != 'w' && first != '!') return null;

            return base.Parse(className);
        }
    }
}

