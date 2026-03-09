using System;

namespace Tailbox.Compiler.Plugins
{
    public sealed class BackgroundRepeatPlugin : ICompilerPlugin
    {
        public string Name => "backgroundRepeat";

        public string Parse(string utility)
        {
            if (string.IsNullOrEmpty(utility) || utility.Length < 9)
                return null;

            ReadOnlySpan<char> span = utility.AsSpan();
            bool important = false;

            if (span[0] == '!')
            {
                important = true;
                span = span.Slice(1);
                if (span.Length < 9) return null;
            }

            if (span[0] != 'b' || !span.StartsWith("bg-"))
                return null;

            ReadOnlySpan<char> suffix = span.Slice(3);

            return suffix switch
            {
                "repeat" => important ? "background-repeat: repeat !important;" : "background-repeat: repeat;",
                "no-repeat" => important ? "background-repeat: no-repeat !important;" : "background-repeat: no-repeat;",
                "repeat-x" => important ? "background-repeat: repeat-x !important;" : "background-repeat: repeat-x;",
                "repeat-y" => important ? "background-repeat: repeat-y !important;" : "background-repeat: repeat-y;",
                "repeat-round" => important ? "background-repeat: round !important;" : "background-repeat: round;",
                "repeat-space" => important ? "background-repeat: space !important;" : "background-repeat: space;",
                _ => null
            };
        }
    }
}
