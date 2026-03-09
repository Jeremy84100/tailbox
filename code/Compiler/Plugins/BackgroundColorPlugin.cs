using System.Collections.Generic;

namespace Tailbox.Compiler.Plugins
{
    public class BackgroundColorPlugin : UtilityPlugin
    {
        protected override bool IsColorProperty => true;
        protected override Dictionary<string, string> Theme => DefaultTheme.Colors;
        
        public override string Name => "backgroundColor";

        private static readonly Dictionary<string, string[]> _config = new()
        {
            { "bg", new[] { "background-color" } }
        };
        protected override Dictionary<string, string[]> Config => _config;
    }
}

