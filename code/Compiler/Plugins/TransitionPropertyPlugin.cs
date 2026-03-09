namespace Tailbox.Compiler.Plugins
{
    public sealed class TransitionPropertyPlugin : ICompilerPlugin
    {
        public string Name => "transitionProperty";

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
                if (span.Length < 10) return null;
            }

            if (span[0] != 't' || !span.StartsWith("transition"))
                return null;

            if (span.Length == 10)
            {
                return important ? "transition: all 0.15s ease !important;" : "transition: all 0.15s ease;";
            }

            if (span.Length < 12 || span[10] != '-') return null;

            ReadOnlySpan<char> suffix = span.Slice(11);
            
            return suffix switch
            {
                "none"      => important ? "transition: none !important;" : "transition: none;",
                "all"       => important ? "transition: all 0.15s ease !important;" : "transition: all 0.15s ease;",
                "colors"    => important ? "transition: all 0.15s ease !important;" : "transition: all 0.15s ease;",
                "opacity"   => important ? "transition: opacity 0.15s ease !important;" : "transition: opacity 0.15s ease;",
                "shadow"    => important ? "transition: box-shadow 0.15s ease !important;" : "transition: box-shadow 0.15s ease;",
                "transform" => important ? "transition: transform 0.15s ease !important;" : "transition: transform 0.15s ease;",
                _ => null
            };
        }
    }
}
