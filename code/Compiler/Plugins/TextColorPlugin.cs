using System.Collections.Generic;

namespace Tailbox.Compiler.Plugins
{
    public class TextColorPlugin : UtilityPlugin
    {
        protected override bool IsColorProperty => true;
        protected override Dictionary<string, string> Theme => DefaultTheme.Colors;

        public override string Name => "textColor";

        private static readonly Dictionary<string, string[]> _config = new()
        {
            { "text", new[] { "color" } }
        };

        protected override Dictionary<string, string[]> Config => _config;

        public override string Parse(string utility)
        {
            if (string.IsNullOrEmpty(utility) || utility.Length < 6) 
                return null;
            
            char first = utility[0];
            if (first != 't' && first != '!') 
                return null;

            return base.Parse(utility);
        }
    }
}

