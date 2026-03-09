using System.Collections.Generic;
using System.Globalization;

namespace Tailbox.Compiler.Plugins
{
    public sealed class TransitionDelayPlugin : ICompilerPlugin
    {
        public string Name => "transitionDelay";

        public string Parse(string utility)
        {
            if (string.IsNullOrEmpty(utility) || utility.Length < 8) 
                return null;

            ReadOnlySpan<char> span = utility.AsSpan();
            bool important = false;

            if (span[0] == '!')
            {
                important = true;
                span = span.Slice(1);
            }

            if (span.Length < 8 || span[0] != 'd' || !span.StartsWith("delay-"))
                return null;

            ReadOnlySpan<char> suffix = span.Slice(6);
            string importantSuffix = important ? " !important;" : ";";

            if (suffix.Length >= 4 && suffix[0] == '[' && suffix[suffix.Length - 1] == ']')
            {
                ReadOnlySpan<char> inner = suffix.Slice(1, suffix.Length - 2);
                string seconds = MsToSeconds(inner);
                if (seconds != null)
                {
                    return string.Concat("transition-delay: ", seconds, importantSuffix);
                }
                return null;
            }

            string keyStr = suffix.ToString();
            if (DefaultTheme.TransitionDelay.TryGetValue(keyStr, out string val))
            {
                return string.Concat("transition-delay: ", val, importantSuffix);
            }

            return null;
        }

        private string MsToSeconds(ReadOnlySpan<char> span)
        {
            while (span.Length > 0 && span[0] == ' ') span = span.Slice(1);
            while (span.Length > 0 && span[span.Length - 1] == ' ') span = span.Slice(0, span.Length - 1);
            
            if (span.EndsWith("ms"))
            {
                ReadOnlySpan<char> numSpan = span.Slice(0, span.Length - 2);
                if (double.TryParse(numSpan, NumberStyles.Any, CultureInfo.InvariantCulture, out double ms))
                    return (ms / 1000.0).ToString("0.###", CultureInfo.InvariantCulture);
            }
            else if (span.EndsWith("s"))
            {
                return span.Slice(0, span.Length - 1).ToString();
            }
            else if (double.TryParse(span, NumberStyles.Any, CultureInfo.InvariantCulture, out double raw))
            {
                return (raw / 1000.0).ToString("0.###", CultureInfo.InvariantCulture);
            }

            return null;
        }
    }
}
