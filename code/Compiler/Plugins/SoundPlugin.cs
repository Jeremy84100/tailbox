using System.Collections.Generic;

namespace Tailbox.Compiler.Plugins
{
    public sealed class SoundPlugin : ICompilerPlugin
    {
        public string Name => "sound";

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

            char first = span[0];
            if (first != 's' || !span.StartsWith("sound-"))
                return null;

            ReadOnlySpan<char> property;
            ReadOnlySpan<char> nameSpan;

            if (span.StartsWith("sound-in-") && span.Length > 9)
            {
                property = "sound-in: \"";
                nameSpan = span.Slice(9);
            }
            else if (span.StartsWith("sound-out-") && span.Length > 10)
            {
                property = "sound-out: \"";
                nameSpan = span.Slice(10);
            }
            else
            {
                return null;
            }

            string importantSuffix = important ? "\" !important;" : "\";";
            return string.Concat(property, nameSpan, importantSuffix);
        }
    }
}
