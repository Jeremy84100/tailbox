using System.Collections.Generic;

namespace Tailbox.Compiler.Plugins
{
    public sealed class FontWeightPlugin : UtilityPlugin
    {
        public override string Name => "fontWeight";

        private static readonly Dictionary<string, string[]> _config = new()

        {
            { "font", new[] { "font-weight" } }
        };
        protected override Dictionary<string, string[]> Config => _config;
        protected override double? NumericMultiplier => null;

        protected override Dictionary<string, string> Theme => DefaultTheme.FontWeight;

        public override string Parse(string className)
        {
            if (string.IsNullOrEmpty(className) || className.Length < 8) return null;

            char first = className[0];

            if (first != 'f' && first != '!') return null;

            return base.Parse(className);
        }
    }
}

