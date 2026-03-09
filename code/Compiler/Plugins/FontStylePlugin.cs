using System;

namespace Tailbox.Compiler.Plugins
{
    public sealed class FontStylePlugin : ICompilerPlugin
    {
        public string Name => "fontStyle";

        public string Parse(string utility)
        {
            if (string.IsNullOrEmpty(utility) || utility.Length < 6)
                return null;

            ReadOnlySpan<char> span = utility.AsSpan();
            bool important = false;

            if (span[0] == '!')
            {
                important = true;
                span = span.Slice(1);
            }

            return span switch
            {
                "italic" => important ? "font-style: italic !important;" : "font-style: italic;",
                "not-italic" => important ? "font-style: normal !important;" : "font-style: normal;",
                _ => null
            };
        }
    }
}
