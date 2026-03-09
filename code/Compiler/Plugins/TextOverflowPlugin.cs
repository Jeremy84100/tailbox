namespace Tailbox.Compiler.Plugins
{
    public sealed class TextOverflowPlugin : ICompilerPlugin
    {
        public string Name => "textOverflow";

        public string Parse(string utility)
        {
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
            if (first != 't')
                return null;

            return span switch
            {
                "truncate" => important ? "overflow: hidden !important; text-overflow: ellipsis !important; white-space: nowrap !important;" : "overflow: hidden; text-overflow: ellipsis; white-space: nowrap;",
                "text-ellipsis" => important ? "text-overflow: ellipsis !important;" : "text-overflow: ellipsis;",
                "text-clip" => important ? "text-overflow: clip !important;" : "text-overflow: clip;",
                _ => null
            };
        }
    }
}
