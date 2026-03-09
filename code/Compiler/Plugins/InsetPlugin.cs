using System.Collections.Generic;

namespace Tailbox.Compiler.Plugins
{
    public sealed class InsetPlugin : UtilityPlugin
    {
        public override string Name => "inset";

        private static readonly Dictionary<string, string[]> _config = new()
        {
            { "inset", new[] { "top", "right", "bottom", "left" } },
            { "inset-x", new[] { "left", "right" } },
            { "inset-y", new[] { "top", "bottom" } },
            { "top", new[] { "top" } },
            { "right", new[] { "right" } },
            { "bottom", new[] { "bottom" } },
            { "left", new[] { "left" } }
        };
        protected override Dictionary<string, string[]> Config => _config;

        protected override bool SupportsNegativeValue => true;
        protected override Dictionary<string, string> Theme => DefaultTheme.Inset;

        public override string Parse(string className)
        {
            if (string.IsNullOrEmpty(className) || className.Length < 5) return null;

            char first = className[0];

            if (first != 'i' && first != 't' && first != 'r' && first != 'b' && first != 'l' && first != '-' && first != '!') return null;

            return base.Parse(className);
        }
    }
}
