namespace Tailbox.Compiler.Plugins
{
    public sealed class WhiteSpacePlugin : ICompilerPlugin
    {
        public string Name => "whiteSpace";

        public string Parse(string utility)
        {
            if (string.IsNullOrEmpty(utility) || utility.Length < 14) 
                return null;
                
            ReadOnlySpan<char> span = utility.AsSpan();
            bool important = false;

            if (span[0] == '!')
            {
                important = true;
                span = span.Slice(1);
                if (span.Length < 14) return null;
            }

            if (span[0] != 'w' || !span.StartsWith("whitespace-"))
                return null;

            ReadOnlySpan<char> suffix = span.Slice(11);

            return suffix switch
            {
                "normal" => important ? "white-space: normal !important;" : "white-space: normal;",
                "nowrap" => important ? "white-space: nowrap !important;" : "white-space: nowrap;",
                "pre" => important ? "white-space: pre !important;" : "white-space: pre;",
                "pre-line" => important ? "white-space: pre-line !important;" : "white-space: pre-line;",
                "pre-wrap" => important ? "white-space: pre-wrap !important;" : "white-space: pre-wrap;",
                "break-spaces" => important ? "white-space: break-spaces !important;" : "white-space: break-spaces;",
                _ => null
            };
        }
    }
}
