using System.Collections.Generic;

namespace Tailbox.Compiler.Plugins
{
    public class MinHeightPlugin : UtilityPlugin
    {
        public override string Name => "minHeight";

        private static readonly Dictionary<string, string[]> _config = new()
        {
            { "min-h", new[] { "min-height" } }
        };

        private static readonly Dictionary<string, string> _theme = InitTheme();

        private static Dictionary<string, string> InitTheme()
        {
            var theme = new Dictionary<string, string>(DefaultTheme.Spacing);
            theme["0"] = "0px";
            theme["full"] = "100%";
            theme["screen"] = "100vh";
            return theme;
        }

        protected override Dictionary<string, string[]> Config => _config;
        protected override Dictionary<string, string> Theme => _theme;

        public override string Parse(string utility)
        {
            if (string.IsNullOrEmpty(utility) || utility.Length < 7) 
                return null;
            
            char first = utility[0];
            if (first != 'm' && first != '!') 
                return null;

            return base.Parse(utility);
        }
    }
}

