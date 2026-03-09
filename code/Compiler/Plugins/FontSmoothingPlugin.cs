using System;

namespace Tailbox.Compiler.Plugins
{
    public sealed class FontSmoothingPlugin : ICompilerPlugin
    {
        public string Name => "fontSmoothing";

        public string Parse(string utility)
        {
            if (string.IsNullOrEmpty(utility) || utility.Length < 11)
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
                "antialiased"          => important ? "font-smooth: always !important;" : "font-smooth: always;",
                "subpixel-antialiased" => important ? "font-smooth: auto !important;" : "font-smooth: auto;",
                _ => null
            };
        }
    }
}
