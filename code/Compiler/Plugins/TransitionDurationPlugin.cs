using System.Globalization;

namespace Tailbox.Compiler.Plugins
{
    public sealed class TransitionDurationPlugin : ICompilerPlugin
    {
        public string Name => "transitionDuration";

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
            }

            if (span.Length < 10 || span[0] != 'd' || !span.StartsWith("duration-"))
                return null;

            ReadOnlySpan<char> suffix = span.Slice(9);
            string importantSuffix = important ? "s ease !important;" : "s ease;";

            if (suffix.Length >= 4 && suffix[0] == '[' && suffix[suffix.Length - 1] == ']')
            {
                ReadOnlySpan<char> inner = suffix.Slice(1, suffix.Length - 2);
                string seconds = MsToSeconds(inner);
                if (seconds != null)
                {
                    return string.Concat("transition: all ", seconds, importantSuffix);
                }
                return null;
            }

            string keyStr = suffix.ToString();
            if (DefaultTheme.TransitionDuration.TryGetValue(keyStr, out string val))
            {
                return string.Concat("transition: all ", val, importantSuffix);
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
