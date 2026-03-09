using System.Collections.Generic;

namespace Tailbox.Compiler.Plugins
{
    /// <summary>
    /// Handles Tailwind CSS max-width utilities including named breakpoints and spacing scale.
    /// </summary>
    public class MaxWidthPlugin : UtilityPlugin
    {
        public override string Name => "maxWidth";

        private static readonly Dictionary<string, string[]> _config = new()
        {
            { "max-w", new[] { "max-width" } }
        };

        private static readonly Dictionary<string, string> _theme = InitTheme();

        private static Dictionary<string, string> InitTheme()
        {
            var theme = new Dictionary<string, string>(DefaultTheme.Spacing);
            theme["0"]       = "0px";
            theme["none"]    = "none";
            theme["full"]    = "100%";
            // Named breakpoints (Tailwind v3 scale)
            theme["xs"]      = "20rem";    // 320px
            theme["sm"]      = "24rem";    // 384px
            theme["md"]      = "28rem";    // 448px
            theme["lg"]      = "32rem";    // 512px
            theme["xl"]      = "36rem";    // 576px
            theme["2xl"]     = "42rem";    // 672px
            theme["3xl"]     = "48rem";    // 768px
            theme["4xl"]     = "56rem";    // 896px
            theme["5xl"]     = "64rem";    // 1024px
            theme["6xl"]     = "72rem";    // 1152px
            theme["7xl"]     = "80rem";    // 1280px
            // Screen aliases
            theme["screen-sm"]  = "640px";
            theme["screen-md"]  = "768px";
            theme["screen-lg"]  = "1024px";
            theme["screen-xl"]  = "1280px";
            theme["screen-2xl"] = "1536px";
            return theme;
        }

        protected override Dictionary<string, string[]> Config => _config;
        protected override Dictionary<string, string> Theme => _theme;

        public override string Parse(string utility)
        {
            if (string.IsNullOrEmpty(utility) || utility.Length < 6) 
                return null;
            
            char first = utility[0];
            if (first != 'm' && first != '!') 
                return null;

            return base.Parse(utility);
        }
    }
}
