using System.Collections.Generic;

namespace Tailbox.Compiler.Plugins
{
    public sealed class PointerEventsPlugin : ICompilerPlugin
    {
        public string Name => "pointerEvents";

        public string Parse(string utility)
        {
            if (string.IsNullOrEmpty(utility) || utility.Length < 18) 
                return null;

            ReadOnlySpan<char> span = utility.AsSpan();
            bool important = false;

            if (span[0] == '!')
            {
                important = true;
                span = span.Slice(1);
                if (span.Length < 18) return null;
            }

            if (span[0] != 'p' || !span.StartsWith("pointer-events-"))
                return null;

            return span switch
            {
                "pointer-events-none" => important ? "pointer-events: none !important;" : "pointer-events: none;",
                "pointer-events-auto" => important ? "pointer-events: all !important;" : "pointer-events: all;",
                "pointer-events-all"  => important ? "pointer-events: all !important;" : "pointer-events: all;",
                _ => null
            };
        }
    }
}
