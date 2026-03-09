using System.Collections.Generic;

namespace Tailbox.Compiler.Plugins
{
    public sealed class FlexGrowPlugin : UtilityPlugin
    {
        public override string Name => "flexGrow";

        private static readonly Dictionary<string, string[]> _config = new()
        {
            { "grow", new[] { "flex-grow" } },
            { "flex-grow", new[] { "flex-grow" } }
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
            if (string.IsNullOrEmpty(className) || className.Length < 4) return null;

            char first = className[0];

            if (first != 'g' && first != 'f' && first != '!') return null;

            return base.Parse(className);
        }
    }
}

