using System.Collections.Generic;

namespace Tailbox.Compiler.Plugins
{
    public class ZIndexPlugin : UtilityPlugin
    {
        public override string Name => "zIndex";

        private static readonly Dictionary<string, string[]> _config = new()

        {
            { "z", new[] { "z-index" } }
        };
        protected override Dictionary<string, string[]> Config => _config;

        protected override bool SupportsNegativeValue => true;
        protected override double? NumericMultiplier => null;
        protected override Dictionary<string, string> Theme => DefaultTheme.ZIndex;

        public override string Parse(string className)
        {
            if (string.IsNullOrEmpty(className) || className.Length < 3) return null;
            
            char first = className[0];
            if (first != 'z' && first != '-' && first != '!') return null;

            return base.Parse(className);
        }
    }
}

