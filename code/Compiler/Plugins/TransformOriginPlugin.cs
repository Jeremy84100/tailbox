using System.Collections.Generic;

namespace Tailbox.Compiler.Plugins
{
    public class TransformOriginPlugin : UtilityPlugin
    {
        public override string Name => "transformOrigin";

        private static readonly Dictionary<string, string[]> _config = new()
        {
            { "origin", new[] { "transform-origin" } }
        };

        private static readonly Dictionary<string, string> _theme = new()
        {
            { "center", "50% 50%" },
            { "top", "50% 0%" },
            { "top-right", "100% 0%" },
            { "right", "100% 50%" },
            { "bottom-right", "100% 100%" },
            { "bottom", "50% 100%" },
            { "bottom-left", "0% 100%" },
            { "left", "0% 50%" },
            { "top-left", "0% 0%" }
        };

        protected override Dictionary<string, string[]> Config => _config;
        protected override Dictionary<string, string> Theme => _theme;
        protected override double? NumericMultiplier => null;

        public override string Parse(string utility)
        {
            if (string.IsNullOrEmpty(utility) || utility.Length < 10) 
                return null;
            
            char first = utility[0];
            // Match origin or !origin
            if (first != 'o' && first != '!') 
                return null;

            return base.Parse(utility);
        }
    }
}
