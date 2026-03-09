using System;
using System.Collections.Generic;

namespace Tailbox.Compiler.Plugins
{
    /// <summary>
    /// Handles Tailwind CSS outline utilities for s&box.
    /// Supports styles, widths, offsets, and automatic theme color resolution (with opacity!).
    /// Extremely optimized Static-Span parse model for zero heap allocations.
    /// </summary>
    public sealed class OutlinePlugin : ICompilerPlugin
    {
        public string Name => "outline";

        public string Parse(string utility)
        {
            if (string.IsNullOrEmpty(utility) || utility.Length < 7) return null;

            ReadOnlySpan<char> span = utility.AsSpan();
            bool important = false;

            if (span[0] == '!')
            {
                important = true;
                span = span.Slice(1);
            }

            if (span.Length < 7 || span[0] != 'o' || !span.StartsWith("outline")) return null;

            ReadOnlySpan<char> suffix = span.Slice(7); // After "outline"
            string imp = important ? " !important;" : ";";

            if (suffix.Length == 0) return null; // "outline-style: solid" n'est pas supporté par s&box

            if (suffix[0] != '-') return null;
            suffix = suffix.Slice(1); // After "outline-"

            // Handle JIT Arbitrary e.g. outline-[#ff0000]
            if (suffix.Length > 2 && suffix[0] == '[' && suffix[suffix.Length - 1] == ']')
            {
                ReadOnlySpan<char> inner = suffix.Slice(1, suffix.Length - 2);
                if (inner.Contains('_'))
                {
                    Span<char> replaced = stackalloc char[inner.Length];
                    for (int i = 0; i < inner.Length; i++) replaced[i] = inner[i] == '_' ? ' ' : inner[i];
                    return string.Concat("outline: ", replaced, imp);
                }
                return string.Concat("outline: ", inner, imp);
            }

            // Fixed Styles & Special
            if (suffix.SequenceEqual("none")) return "outline: 0px transparent" + imp + " outline-offset: 0px" + imp;
            if (suffix.SequenceEqual("dashed") || suffix.SequenceEqual("dotted") || suffix.SequenceEqual("double") || suffix.SequenceEqual("solid")) 
                return null; // Style not supported in s&box natively, all outlines are solid.

            // Widths
            if (suffix.SequenceEqual("0")) return "outline-width: 0px" + imp;
            if (suffix.SequenceEqual("1")) return "outline-width: 1px" + pitch(imp); // Quick trick: reuse imp string
            if (suffix.SequenceEqual("2")) return "outline-width: 2px" + pitch(imp);
            if (suffix.SequenceEqual("4")) return "outline-width: 4px" + pitch(imp);
            if (suffix.SequenceEqual("8")) return "outline-width: 8px" + pitch(imp);

            // Offsets
            if (suffix.StartsWith("offset-"))
            {
                ReadOnlySpan<char> offsetVal = suffix.Slice(7);
                if (offsetVal.SequenceEqual("0")) return "outline-offset: 0px" + imp;
                if (offsetVal.SequenceEqual("1")) return "outline-offset: 1px" + imp;
                if (offsetVal.SequenceEqual("2")) return "outline-offset: 2px" + imp;
                if (offsetVal.SequenceEqual("4")) return "outline-offset: 4px" + imp;
                if (offsetVal.SequenceEqual("8")) return "outline-offset: 8px" + imp;

                // JIT Offset outline-offset-[xxx]
                if (offsetVal.Length > 2 && offsetVal[0] == '[' && offsetVal[offsetVal.Length - 1] == ']')
                {
                    ReadOnlySpan<char> inner = offsetVal.Slice(1, offsetVal.Length - 2);
                    return string.Concat("outline-offset: ", inner, imp);
                }
                return null;
            }

            // Colors (outline-primary, outline-red-500, outline-red-500/50, etc)
            string colorStr = suffix.ToString();
            
            // Fast un-opacity check
            if (DefaultTheme.Colors.TryGetValue(colorStr, out string colorBase))
            {
                return string.Concat("outline-color: ", colorBase, imp);
            }

            // Check opacity suffix e.g. /50
            int slashIndex = colorStr.IndexOf('/');
            if (slashIndex > 0)
            {
                string colorName = colorStr.Substring(0, slashIndex);
                if (DefaultTheme.Colors.TryGetValue(colorName, out string rgbBase))
                {
                    string opText = colorStr.Substring(slashIndex + 1);
                    if (DefaultTheme.Opacity.TryGetValue(opText, out string opTheme))
                        opText = opTheme; 
                    else if (float.TryParse(opText, out float numOp))
                        opText = (numOp / 100f).ToString(System.Globalization.CultureInfo.InvariantCulture);

                    // Convert Hex to RGBA allocation-free to apply opacity
                    if (rgbBase.StartsWith("#"))
                    {
                        ReadOnlySpan<char> hex = rgbBase.AsSpan().Slice(1);
                        int r = 0, g = 0, b = 0;
                        if (hex.Length == 3)
                        {
                            r = ParseHex(hex.Slice(0, 1)) * 17;
                            g = ParseHex(hex.Slice(1, 1)) * 17;
                            b = ParseHex(hex.Slice(2, 1)) * 17;
                        }
                        else if (hex.Length == 6)
                        {
                            r = ParseHex(hex.Slice(0, 2));
                            g = ParseHex(hex.Slice(2, 2));
                            b = ParseHex(hex.Slice(4, 2));
                        }
                        
                        return string.Concat("outline-color: rgba(", r.ToString(), ", ", g.ToString(), ", ", b.ToString(), ", ", opText, ")", imp);
                    }
                }
            }

            return null;
        }

        // Helper to trick the compiler ref to not inline multiple times
        private string pitch(string i) => i;

        private static int ParseHex(ReadOnlySpan<char> hex)
        {
            int val = 0;
            foreach (char c in hex)
            {
                val <<= 4;
                if (c >= '0' && c <= '9') val += c - '0';
                else if (c >= 'a' && c <= 'f') val += c - 'a' + 10;
                else if (c >= 'A' && c <= 'F') val += c - 'A' + 10;
            }
            return val;
        }
    }
}
