using System.Collections.Generic;

namespace Tailbox.Compiler.Plugins
{
    public class SizePlugin : UtilityPlugin
    {
        public override string Name => "size";

        private static readonly Dictionary<string, string[]> _config = new()
        {
            { "size", new[] { "width", "height" } }
        };
        protected override Dictionary<string, string[]> Config => _config;

        private static readonly Dictionary<string, string> _theme = new Dictionary<string, string>(DefaultTheme.Spacing)
        {
            { "auto", "auto" },
            { "full", "100%" }
        };
        protected override Dictionary<string, string> Theme => _theme;

        public override string Parse(string utility)
        {
            if (string.IsNullOrEmpty(utility) || utility.Length < 6) 
                return null;
            
            char first = utility[0];
            if (first != 's' && first != '!') 
                return null;

            return base.Parse(utility);
        }
    }
}
