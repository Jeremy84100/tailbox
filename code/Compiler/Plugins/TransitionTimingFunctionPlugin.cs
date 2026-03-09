namespace Tailbox.Compiler.Plugins
{
    public sealed class TransitionTimingFunctionPlugin : ICompilerPlugin
    {
        public string Name => "transitionTimingFunction";

        public string Parse(string utility)
        {
            if (string.IsNullOrEmpty(utility) || utility.Length < 7) 
                return null;

            ReadOnlySpan<char> span = utility.AsSpan();
            bool important = false;

            if (span[0] == '!')
            {
                important = true;
                span = span.Slice(1);
                if (span.Length < 7) return null;
            }

            if (span[0] != 'e' || !span.StartsWith("ease-"))
                return null;

            ReadOnlySpan<char> suffix = span.Slice(5);

            return suffix switch
            {
                "linear" => important ? "transition: all 0.15s linear !important;" : "transition: all 0.15s linear;",
                "in"     => important ? "transition: all 0.15s ease-in !important;" : "transition: all 0.15s ease-in;",
                "out"    => important ? "transition: all 0.15s ease-out !important;" : "transition: all 0.15s ease-out;",
                "in-out" => important ? "transition: all 0.15s ease-in-out !important;" : "transition: all 0.15s ease-in-out;",
                _ => null
            };
        }
    }
}
