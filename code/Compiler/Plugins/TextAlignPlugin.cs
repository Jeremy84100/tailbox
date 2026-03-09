namespace Tailbox.Compiler.Plugins
{
    public sealed class TextAlignPlugin : ICompilerPlugin
    {
        public string Name => "textAlign";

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
            if (first != 't' || !span.StartsWith("text-"))
                return null;

            return span switch
            {
                "text-left" => important ? "text-align: left !important;" : "text-align: left;",
                "text-center" => important ? "text-align: center !important;" : "text-align: center;",
                "text-right" => important ? "text-align: right !important;" : "text-align: right;",
                _ => null
            };
        }
    }
}
