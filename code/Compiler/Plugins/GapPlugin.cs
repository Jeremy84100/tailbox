using System.Collections.Generic;

namespace Tailbox.Compiler.Plugins
{
    public sealed class GapPlugin : UtilityPlugin
    {
        public override string Name => "gap";

        private static readonly Dictionary<string, string[]> _config = new()

        {
            { "gap", new[] { "gap" } },
            { "gap-x", new[] { "column-gap" } },
            { "gap-y", new[] { "row-gap" } }
        };
        protected override Dictionary<string, string[]> Config => _config;

        protected override Dictionary<string, string> Theme => DefaultTheme.Spacing;

        public override string Parse(string className)
        {
            if (string.IsNullOrEmpty(className) || className.Length < 5) return null;

            char first = className[0];

            if (first != 'g' && first != '!') return null;

            return base.Parse(className);
        }
    }
}

