using System;

namespace Tailbox.Compiler.Plugins
{
    public sealed class FlexPlugin : ICompilerPlugin
    {
        public string Name => "flex";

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
                "flex-1" => important ? "flex-grow: 1 !important; flex-shrink: 1 !important; flex-basis: 0% !important;" : "flex-grow: 1; flex-shrink: 1; flex-basis: 0%;",
                "flex-auto" => important ? "flex-grow: 1 !important; flex-shrink: 1 !important; flex-basis: auto !important;" : "flex-grow: 1; flex-shrink: 1; flex-basis: auto;",
                "flex-initial" => important ? "flex-grow: 0 !important; flex-shrink: 1 !important; flex-basis: auto !important;" : "flex-grow: 0; flex-shrink: 1; flex-basis: auto;",
                "flex-none" => important ? "flex-grow: 0 !important; flex-shrink: 0 !important; flex-basis: auto !important;" : "flex-grow: 0; flex-shrink: 0; flex-basis: auto;",
                _ => null
            };
        }
    }
}
