using System.Collections.Generic;

namespace Tailbox.Compiler.Plugins
{
    public class OpacityPlugin : UtilityPlugin
    {
        public override string Name => "opacity";

        private static readonly Dictionary<string, string[]> _config = new()
        {
            { "opacity", new[] { "opacity" } }
        };

        protected override Dictionary<string, string[]> Config => _config;
        protected override Dictionary<string, string> Theme => DefaultTheme.Opacity;
        protected override double? NumericMultiplier => 0.01;
        protected override string NumericUnit => "";

        public override string Parse(string utility)
        {
            if (string.IsNullOrEmpty(utility) || utility.Length < 9) 
                return null;
            
            char first = utility[0];
            if (first != 'o' && first != '!') 
                return null;

            return base.Parse(utility);
        }
    }
}

