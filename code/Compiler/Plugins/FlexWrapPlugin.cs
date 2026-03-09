using System.Collections.Generic;

namespace Tailbox.Compiler.Plugins
{
    public sealed class FlexWrapPlugin : UtilityPlugin
    {
        public override string Name => "flexWrap";

        private static readonly Dictionary<string, string[]> _config = new()
        {
            { "flex", new[] { "flex-wrap" } }
        };
        protected override Dictionary<string, string[]> Config => _config;

        private static readonly Dictionary<string, string> _theme = new()
        {
            { "wrap", "wrap" },
            { "wrap-reverse", "wrap-reverse" },
            { "nowrap", "nowrap" }
        };
        protected override Dictionary<string, string> Theme => _theme;

        public override string Parse(string className)
        {
            if (string.IsNullOrEmpty(className) || className.Length < 9) return null;

            char first = className[0];

            if (first != 'f' && first != '!') return null;
            
            // Prevent picking up numeric flex modifiers
            if (char.IsDigit(className[className.Length - 1])) return null;

            return base.Parse(className);
        }
    }
}

