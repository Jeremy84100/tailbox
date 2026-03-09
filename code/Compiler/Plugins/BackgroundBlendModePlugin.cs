using System;

namespace Tailbox.Compiler.Plugins
{
    public sealed class BackgroundBlendModePlugin : ICompilerPlugin
    {
        public string Name => "backgroundBlendMode";

        public string Parse(string utility)
        {
            if (string.IsNullOrEmpty(utility) || utility.Length < 10)
                return null;

            ReadOnlySpan<char> span = utility.AsSpan();
            bool important = false;

            if (span[0] == '!')
            {
                important = true;
                span = span.Slice(1);
                if (span.Length < 10) return null;
            }

            if (span[0] != 'b' || !span.StartsWith("bg-blend-"))
                return null;

            return span.Slice(9) switch
            {
                "normal" => important ? "background-blend-mode: normal !important;" : "background-blend-mode: normal;",
                "multiply" => important ? "background-blend-mode: multiply !important;" : "background-blend-mode: multiply;",
                "lighten" => important ? "background-blend-mode: lighten !important;" : "background-blend-mode: lighten;",
                _ => null
            };
        }
    }
}
