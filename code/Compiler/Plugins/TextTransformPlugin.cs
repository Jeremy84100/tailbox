namespace Tailbox.Compiler.Plugins
{
    public sealed class TextTransformPlugin : ICompilerPlugin
    {
        public string Name => "textTransform";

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

            char first = span[0];
            if (first != 'u' && first != 'l' && first != 'c' && first != 'n')
                return null;

            return span switch
            {
                "uppercase" => important ? "text-transform: uppercase !important;" : "text-transform: uppercase;",
                "lowercase" => important ? "text-transform: lowercase !important;" : "text-transform: lowercase;",
                "capitalize" => important ? "text-transform: capitalize !important;" : "text-transform: capitalize;",
                "normal-case" => important ? "text-transform: none !important;" : "text-transform: none;",
                _ => null
            };
        }
    }
}
