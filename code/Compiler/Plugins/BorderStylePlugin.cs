namespace Tailbox.Compiler.Plugins
{
    public sealed class BorderStylePlugin : ICompilerPlugin
    {
        public string Name => "borderStyle";

        public string Parse(string utility)
        {
            if (string.IsNullOrEmpty(utility) || utility.Length < 11) 
                return null;
                
            ReadOnlySpan<char> span = utility.AsSpan();
            bool important = false;

            if (span[0] == '!')
            {
                important = true;
                span = span.Slice(1);
                if (span.Length < 11) return null;
            }

            if (span[0] != 'b' || !span.StartsWith("border-"))
                return null;

            ReadOnlySpan<char> suffix = span.Slice(7);

            return suffix switch
            {
                "solid" => important ? "border-style: solid !important;" : "border-style: solid;",
                "dashed" => important ? "border-style: dashed !important;" : "border-style: dashed;",
                "dotted" => important ? "border-style: dotted !important;" : "border-style: dotted;",
                "double" => important ? "border-style: double !important;" : "border-style: double;",
                "hidden" => important ? "border-style: hidden !important;" : "border-style: hidden;",
                "none" => important ? "border-style: none !important;" : "border-style: none;",
                _ => null
            };
        }
    }
}
