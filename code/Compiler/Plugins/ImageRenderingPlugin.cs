using System;

namespace Tailbox.Compiler.Plugins
{
    public sealed class ImageRenderingPlugin : ICompilerPlugin
    {
        public string Name => "imageRendering";

        public string Parse(string utility)
        {
            if (string.IsNullOrEmpty(utility) || utility.Length < 13) 
                return null;

            ReadOnlySpan<char> span = utility.AsSpan();
            bool important = false;

            if (span[0] == '!')
            {
                important = true;
                span = span.Slice(1);
                if (span.Length < 13) return null;
            }

            if (span[0] != 'r' || !span.StartsWith("rendering-"))
                return null;

            ReadOnlySpan<char> suffix = span.Slice(10);

            if (suffix.Length >= 2 && suffix[0] == '[' && suffix[suffix.Length - 1] == ']')
            {
                ReadOnlySpan<char> inner = suffix.Slice(1, suffix.Length - 2);
                string importantSuffix = important ? " !important;" : ";";

                if (inner.Contains('_'))
                {
                    Span<char> replaced = stackalloc char[inner.Length];
                    for (int i = 0; i < inner.Length; i++)
                    {
                        replaced[i] = inner[i] == '_' ? ' ' : inner[i];
                    }
                    return string.Concat("image-rendering: ", replaced, importantSuffix);
                }
                
                return string.Concat("image-rendering: ", inner, importantSuffix);
            }

            return suffix switch
            {
                "auto"       => important ? "image-rendering: auto !important;" : "image-rendering: auto;",
                "pixelated"  => important ? "image-rendering: pixelated !important;" : "image-rendering: pixelated;",
                "crisp"      => important ? "image-rendering: nearest-neighbour !important;" : "image-rendering: nearest-neighbour;",
                "bilinear"   => important ? "image-rendering: bilinear !important;" : "image-rendering: bilinear;",
                "trilinear"  => important ? "image-rendering: trilinear !important;" : "image-rendering: trilinear;",
                "point"      => important ? "image-rendering: point !important;" : "image-rendering: point;",
                "anisotropic" => important ? "image-rendering: anisotropic !important;" : "image-rendering: anisotropic;",
                _ => null
            };
        }
    }
}
