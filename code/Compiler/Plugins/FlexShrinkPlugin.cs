using System.Collections.Generic;

namespace Tailbox.Compiler.Plugins
{
    public sealed class FlexShrinkPlugin : UtilityPlugin
    {
        public override string Name => "flexShrink";

        private static readonly Dictionary<string, string[]> _config = new()
        {
            { "shrink", new[] { "flex-shrink" } },
            { "flex-shrink", new[] { "flex-shrink" } }
        };
        protected override Dictionary<string, string[]> Config => _config;
        protected override double? NumericMultiplier => null;

        private static readonly Dictionary<string, string> _theme = new()
        {
            { "DEFAULT", "1" },
            { "0", "0" }
        };
        protected override Dictionary<string, string> Theme => _theme;

        public override string Parse(string className)
        {
            if (string.IsNullOrEmpty(className) || className.Length < 6) return null;

            char first = className[0];

            if (first != 's' && first != 'f' && first != '!') return null;

            return base.Parse(className);
        }
    }
}

