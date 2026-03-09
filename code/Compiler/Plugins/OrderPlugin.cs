using System.Collections.Generic;

namespace Tailbox.Compiler.Plugins
{
    public class OrderPlugin : UtilityPlugin
    {
        public override string Name => "order";

        private static readonly Dictionary<string, string[]> _config = new()
        {
            { "order", new[] { "order" } }
        };

        protected override Dictionary<string, string[]> Config => _config;
        protected override Dictionary<string, string> Theme => DefaultTheme.Order;
        protected override double? NumericMultiplier => null;
        
        protected override bool SupportsNegativeValue => true;

        public override string Parse(string utility)
        {
            if (string.IsNullOrEmpty(utility) || utility.Length < 7) 
                return null;
            
            char first = utility[0];
            if (first != 'o' && first != '-' && first != '!') 
                return null;

            return base.Parse(utility);
        }
    }
}

