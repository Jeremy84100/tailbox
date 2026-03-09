namespace Tailbox.Compiler.Plugins
{
    public sealed class TransformPlugin : ICompilerPlugin
    {
        public string Name => "transform";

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

            if (span[0] != 't' || !span.StartsWith("transform-"))
                return null;

            ReadOnlySpan<char> suffix = span.Slice(10);
            
            return suffix switch
            {
                "none" => important ? "transform: none !important;" : "transform: none;",
                _ => null
            };
        }
    }
}
