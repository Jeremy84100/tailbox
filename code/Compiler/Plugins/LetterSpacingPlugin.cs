using System.Collections.Generic;

namespace Tailbox.Compiler.Plugins
{
    public sealed class LetterSpacingPlugin : UtilityPlugin
    {
        public override string Name => "letterSpacing";

        private static readonly Dictionary<string, string[]> _config = new()
        {
            { "tracking", new[] { "letter-spacing" } }
        };
        protected override Dictionary<string, string[]> Config => _config;

        protected override Dictionary<string, string> Theme => DefaultTheme.LetterSpacing;

        public override string Parse(string className)
        {
            if (string.IsNullOrEmpty(className) || className.Length < 10) return null;

            char first = className[0];

            if (first != 't' && first != '-' && first != '!') return null;

            return base.Parse(className);
        }
    }
}

