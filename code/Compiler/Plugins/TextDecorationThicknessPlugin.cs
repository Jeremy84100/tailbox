using System.Collections.Generic;

namespace Tailbox.Compiler.Plugins
{
    public class TextDecorationThicknessPlugin : UtilityPlugin
    {
        public override string Name => "textDecorationThickness";

        private static readonly Dictionary<string, string[]> _config = new()
        {
            { "decoration", new[] { "text-decoration-thickness" } }
        };

        protected override Dictionary<string, string[]> Config => _config;

        protected override Dictionary<string, string> Theme => DefaultTheme.Spacing;

        public override string Parse(string utility)
        {
            if (string.IsNullOrEmpty(utility) || utility.Length < 12) 
                return null;
            
            char first = utility[0];
            // Match decoration or !decoration
            if (first != 'd' && first != '!') 
                return null;

            return base.Parse(utility);
        }
    }
}

