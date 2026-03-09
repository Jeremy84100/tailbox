using System.Collections.Generic;

namespace Tailbox.Compiler.Plugins
{
    public class CursorPlugin : ICompilerPlugin
    {
        public string Name => "cursor";

        private static readonly Dictionary<string, string> _values = new()
        {
            { "cursor-pointer", "cursor: pointer;" },
            { "cursor-wait", "cursor: wait;" },
            { "cursor-text", "cursor: text;" },
            { "cursor-move", "cursor: move;" },
            { "cursor-not-allowed", "cursor: not-allowed;" },
            { "cursor-none", "cursor: none;" },
            { "cursor-progress", "cursor: progress;" },
            { "cursor-crosshair", "cursor: crosshair;" }
        };

        public string Parse(string className)
        {
            if (_values.TryGetValue(className, out string css))
            {
                return css;
            }
            return null;
        }
    }
}
