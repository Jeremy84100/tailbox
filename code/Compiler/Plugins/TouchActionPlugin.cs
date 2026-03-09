namespace Tailbox.Compiler.Plugins
{
    /// <summary>
    /// Handles Tailwind CSS touch-action utilities.
    /// s&box does not support the CSS 'touch-action' property (game UI context, no touch).
    /// These classes are recognized to avoid non-match noise but emit a harmless CSS comment.
    /// </summary>
    public sealed class TouchActionPlugin : ICompilerPlugin
    {
        public string Name => "touchAction";

        public string Parse(string utility)
        {
            if (string.IsNullOrEmpty(utility) || utility.Length < 10) return null;

            ReadOnlySpan<char> span = utility.AsSpan();

            if (span[0] == '!') span = span.Slice(1);

            if (span[0] != 't' || !span.StartsWith("touch-")) return null;

            ReadOnlySpan<char> value = span.Slice(6);

            return value switch
            {
                "none" or "auto" or "pan-x" or "pan-left" or "pan-right" or
                "pan-y" or "pan-up" or "pan-down" or "pinch-zoom" or "manipulation"
                    => "/* touch-action: unsupported in s&box */",
                _ => null
            };
        }
    }
}
