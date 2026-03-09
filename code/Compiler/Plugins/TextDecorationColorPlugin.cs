using System.Collections.Generic;

namespace Tailbox.Compiler.Plugins
{
    public class TextDecorationColorPlugin : UtilityPlugin
    {
        protected override bool IsColorProperty => true;
        protected override Dictionary<string, string> Theme => DefaultTheme.Colors;

        public override string Name => "textDecorationColor";

        private static readonly Dictionary<string, string[]> _config = new()
        {
            { "decoration", new[] { "text-decoration-color" } }
        };

        protected override Dictionary<string, string[]> Config => _config;

        public override string Parse(string utility)
        {
            if (string.IsNullOrEmpty(utility) || utility.Length < 12) 
                return null;
            
            char first = utility[0];
            if (first != 'd' && first != '!') 
                return null;

            return base.Parse(utility);
        }
    }
}

