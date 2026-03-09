using System;

namespace Tailbox.Compiler.Plugins
{
    public sealed class DisplayPlugin : ICompilerPlugin
    {
        public string Name => "display";

        public string Parse(string utility)
        {
            if (string.IsNullOrEmpty(utility) || utility.Length < 4)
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
                "flex" => important ? "display: flex !important;" : "display: flex;",
                "hidden" => important ? "display: none !important;" : "display: none;",
                _ => null
            };
        }
    }
}
