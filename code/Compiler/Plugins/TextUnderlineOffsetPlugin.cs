using System.Collections.Generic;

namespace Tailbox.Compiler.Plugins
{
    public class TextUnderlineOffsetPlugin : UtilityPlugin
    {
        public override string Name => "textUnderlineOffset";

        private static readonly Dictionary<string, string[]> _config = new()
        {
            { "underline-offset", new[] { "text-decoration-underline-offset" } }
        };

        private static readonly Dictionary<string, string> _theme = new()
        {
            { "auto", "auto" },
            { "0", "0px" },
            { "1", "1px" },
            { "2", "2px" },
            { "4", "4px" },
            { "8", "8px" }
        };

        protected override Dictionary<string, string> Theme => _theme;

        public override string Parse(string utility)
        {
            if (string.IsNullOrEmpty(utility) || utility.Length < 18) 
                return null;
            
            char first = utility[0];
            // Match underline-offset or !underline-offset
            if (first != 'u' && first != '!') 
                return null;

            return base.Parse(utility);
        }
    }
}
