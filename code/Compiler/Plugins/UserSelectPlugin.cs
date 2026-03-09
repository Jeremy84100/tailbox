namespace Tailbox.Compiler.Plugins
{
    /// <summary>
    /// Handles Tailwind CSS user-select utilities.
    /// s&box does not support the CSS 'user-select' property.
    /// These classes are recognized to avoid non-match noise but emit a harmless CSS comment.
    /// </summary>
    public sealed class UserSelectPlugin : ICompilerPlugin
    {
        public string Name => "userSelect";

        public string Parse(string utility)
        {
            if (string.IsNullOrEmpty(utility) || utility.Length < 9) return null;

            ReadOnlySpan<char> span = utility.AsSpan();

            if (span[0] == '!') span = span.Slice(1);

            if (span[0] != 's' || !span.StartsWith("select-")) return null;

            ReadOnlySpan<char> value = span.Slice(7);

            return value switch
            {
                "none" or "text" or "all" or "auto" => "/* user-select: unsupported in s&box */",
                _ => null
            };
        }
    }
}
