namespace Tailbox.Compiler.Plugins
{
    /// <summary>
    /// Handles Tailwind CSS position utilities: static, relative, absolute, fixed, sticky.
    /// </summary>
    public sealed class PositionPlugin : ICompilerPlugin
    {
        public string Name => "position";

        public string Parse(string utility)
        {
            if (string.IsNullOrEmpty(utility)) return null;

            ReadOnlySpan<char> span = utility.AsSpan();
            bool important = false;

            if (span[0] == '!')
            {
                important = true;
                span = span.Slice(1);
            }

            if (span.Length < 5) return null;

            char first = span[0];
            // 's' = static, sticky  |  'r' = relative  |  'a' = absolute  |  'f' = fixed
            if (first != 's' && first != 'r' && first != 'a' && first != 'f')
                return null;

            string suffix = important ? " !important;" : ";";

            // Note: s&box does not support 'fixed' or 'sticky'. 
            // 'fixed' is mapped to 'absolute' (closest equivalent in game UI).
            return span switch
            {
                "static"   => "position: static" + suffix,
                "relative" => "position: relative" + suffix,
                "absolute" => "position: absolute" + suffix,
                "fixed"    => "position: absolute" + suffix,
                "sticky"   => "position: relative" + suffix,
                _          => null
            };
        }
    }
}

