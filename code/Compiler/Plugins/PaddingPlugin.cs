using System.Collections.Generic;

namespace Tailbox.Compiler.Plugins
{
    public class PaddingPlugin : UtilityPlugin
    {
        public override string Name => "padding";

        private static readonly Dictionary<string, string[]> _config = new()
        {
            { "p", new[] { "padding" } },
            { "px", new[] { "padding-left", "padding-right" } },
            { "py", new[] { "padding-top", "padding-bottom" } },
            { "pt", new[] { "padding-top" } },
            { "pr", new[] { "padding-right" } },
            { "pb", new[] { "padding-bottom" } },
            { "pl", new[] { "padding-left" } }
        };

        protected override Dictionary<string, string[]> Config => _config;
        protected override Dictionary<string, string> Theme => DefaultTheme.Spacing;

        public override string Parse(string utility)
        {
            if (string.IsNullOrEmpty(utility) || utility.Length < 3) 
                return null;
            
            char first = utility[0];
            if (first != 'p' && first != '!') 
                return null;

            return base.Parse(utility);
        }
    }
}

