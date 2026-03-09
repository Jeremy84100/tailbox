using System;

namespace Tailbox.Compiler.Plugins
{
    public sealed class FontFamilyPlugin : ICompilerPlugin
    {
        public string Name => "fontFamily";

        public string Parse(string utility)
        {
            if (string.IsNullOrEmpty(utility) || utility.Length < 9) return null;

            ReadOnlySpan<char> span = utility.AsSpan();
            bool important = false;

            if (span[0] == '!')
            {
                important = true;
                span = span.Slice(1);
            }

            return span switch
            {
                "font-sans" => important ? "font-family: ui-sans-serif !important;" : "font-family: ui-sans-serif;",
                "font-serif" => important ? "font-family: ui-serif !important;" : "font-family: ui-serif;",
                "font-mono" => important ? "font-family: ui-monospace !important;" : "font-family: ui-monospace;",
                _ => null
            };
        }
    }
}
