namespace Tailbox.Compiler.Plugins
{
    // Maps underline, line-through, and other decoration lines.
    // Zero-allocation implementation inheriting directly from ICompilerPlugin.
    public sealed class TextDecorationPlugin : ICompilerPlugin
    {
        public string Name => "textDecoration";

        public string Parse(string utility)
        {
            // Shortest: overline (8 chars)
            if (string.IsNullOrEmpty(utility) || utility.Length < 8) 
                return null;

            ReadOnlySpan<char> span = utility.AsSpan();
            bool important = false;

            if (span[0] == '!')
            {
                important = true;
                span = span.Slice(1);
                if (span.Length < 8) return null;
            }

            char first = span[0];
            if (first != 'u' && first != 'o' && first != 'l' && first != 'n')
                return null;

            return span switch
            {
                "underline" => important ? "text-decoration-line: underline !important;" : "text-decoration-line: underline;",
                "overline" => important ? "text-decoration-line: overline !important;" : "text-decoration-line: overline;",
                "line-through" => important ? "text-decoration-line: line-through !important;" : "text-decoration-line: line-through;",
                "no-underline" => important ? "text-decoration-line: none !important;" : "text-decoration-line: none;",
                _ => null
            };
        }
    }
}
