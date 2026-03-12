using System;
using System.Collections.Generic;
using System.Globalization;
#if !CLI
using Sandbox;
#endif


namespace Tailbox.Compiler
{
    public abstract class UtilityPlugin : ICompilerPlugin
    {
        public abstract string Name { get; }
        
        protected virtual Dictionary<string, string[]> Config => null;
        protected virtual Dictionary<string, string> Theme => null;
        protected virtual Dictionary<string, string> ThemeOverride => null;

        protected virtual bool SupportsNegativeValue => false;
        protected virtual bool IsColorProperty => false;
        
        /// <summary>
        /// Defines how raw numbers (e.g. mb-18 or duration-150) are scaled. 
        /// Set to null to disable the numeric JIT fallback completely.
        /// </summary>
        protected virtual double? NumericMultiplier => 0.25;
        
        /// <summary>
        /// The CSS unit appended to numeric multiplier fallbacks (e.g. "rem", "s", "deg", "%", or string.Empty).
        /// </summary>
        protected virtual string NumericUnit => "rem";

        public virtual string Parse(string className)
        {
            if (string.IsNullOrEmpty(className) || Config == null) return null;

            bool important = false;
            bool negative = false;
            int offset = 0;

            if (className[0] == '!')
            {
                important = true;
                offset++;
            }

            if (className.Length > offset && className[offset] == '-' && SupportsNegativeValue)
            {
                negative = true;
                offset++;
            }

            ReadOnlySpan<char> span = className.AsSpan(offset);

            foreach (var entry in Config)
            {
                string prefix = entry.Key;

                if (span.StartsWith(prefix))
                {
                    int prefixLen = prefix.Length;

                    if (span.Length > prefixLen && span[prefixLen] == '-')
                    {
                        ReadOnlySpan<char> suffix = span.Slice(prefixLen + 1);
                        string finalValue = ResolveValue(suffix);

                        if (finalValue != null)
                        {
                            return BuildCssRule(entry.Value, finalValue, important, negative);
                        }
                    }
                    else if (span.Length == prefixLen && Theme != null && Theme.TryGetValue("DEFAULT", out string defValue))
                    {
                        return BuildCssRule(entry.Value, defValue, important, negative);
                    }
                }
            }

            return null;
        }

        private string BuildCssRule(string[] properties, string finalValue, bool important, bool negative)
        {
            // Calculate the exact string length required for the CSS rule allocation
            int totalLength = 0;
            int importantLen = important ? 11 : 0; // " !important" length
            int negativeLen = negative ? 1 : 0; 
            
            for (int i = 0; i < properties.Length; i++)
            {
                // property + ": " + [-] + finalValue + [!important] + ";"
                totalLength += properties[i].Length + 2 + negativeLen + finalValue.Length + importantLen + 1;
                if (i < properties.Length - 1) totalLength += 1; // " " (space)
            }

            // Use stack allocation for short CSS rules (< 256 chars)
            if (totalLength <= 256)
            {
                Span<char> dest = stackalloc char[totalLength];
                int pos = 0;
                
                for (int i = 0; i < properties.Length; i++)
                {
                    string prop = properties[i];
                    prop.AsSpan().CopyTo(dest.Slice(pos));
                    pos += prop.Length;
                    
                    dest[pos++] = ':';
                    dest[pos++] = ' ';
                    
                    // Append negative sign if required
                    if (negative)
                    {
                        dest[pos++] = '-';
                    }

                    finalValue.AsSpan().CopyTo(dest.Slice(pos));
                    pos += finalValue.Length;
                    
                    if (important)
                    {
                        " !important".AsSpan().CopyTo(dest.Slice(pos));
                        pos += 11;
                    }
                    
                    dest[pos++] = ';';
                    
                    if (i < properties.Length - 1)
                    {
                        dest[pos++] = ' ';
                    }
                }

                // Create string from buffer
                return dest.ToString();
            }
            else
            {
                // Heap fallback for large CSS rules (> 256 chars)
                char[] dest = new char[totalLength];
                int pos = 0;
                
                for (int i = 0; i < properties.Length; i++)
                {
                    string prop = properties[i];
                    prop.AsSpan().CopyTo(dest.AsSpan(pos));
                    pos += prop.Length;
                    
                    dest[pos++] = ':';
                    dest[pos++] = ' ';
                    
                    if (negative) dest[pos++] = '-';

                    finalValue.AsSpan().CopyTo(dest.AsSpan(pos));
                    pos += finalValue.Length;
                    
                    if (important)
                    {
                        " !important".AsSpan().CopyTo(dest.AsSpan(pos));
                        pos += 11;
                    }
                    
                    dest[pos++] = ';';
                    if (i < properties.Length - 1) dest[pos++] = ' ';
                }

                return new string(dest);
            }
        }

        protected string ResolveValue(ReadOnlySpan<char> suffix)
        {
            // 1. Arbitrary Values (e.g., [#ff0000] or [200px])
            if (suffix.Length >= 2 && suffix[0] == '[' && suffix[suffix.Length - 1] == ']')
            {
                return ParseArbitraryValue(suffix);
            }

            int slashIndex = suffix.LastIndexOf('/');
            
            // 2. Color Opacity Modifiers (e.g., bg-red-500/50, bg-[red]/20)
            if (IsColorProperty && slashIndex != -1)
            {
                var colorBase = suffix.Slice(0, slashIndex);
                var opacityMod = suffix.Slice(slashIndex + 1);
                string colorHex = null;

                if (colorBase.Length >= 2 && colorBase[0] == '[' && colorBase[colorBase.Length - 1] == ']')
                {
                    colorHex = ParseArbitraryValue(colorBase);
                }
                else
                {
                    string colorBaseStr = colorBase.ToString();
                    colorHex = null;

                    // 1. Context-aware theme lookup    
                    if (ThemeParser.CurrentColors != null && ThemeParser.CurrentColors.TryGetValue(colorBaseStr, out string activeContextColor))
                    {
                        colorHex = activeContextColor;
                    }
                    // 2. Specific Override
                    else if (ThemeOverride != null && ThemeOverride.TryGetValue(colorBaseStr, out string tcOver))
                    {
                         colorHex = tcOver;
                    }
                    // 3. Fallback to global static theme
                    else if (Theme != null && Theme.TryGetValue(colorBaseStr, out string tCol))
                    {
                        colorHex = tCol;
                    }
                }

                if (colorHex != null)
                {
                    float? parsedOpacity = null;
                    
                    if (opacityMod.Length >= 2 && opacityMod[0] == '[' && opacityMod[opacityMod.Length - 1] == ']')
                    {
                        var innerOp = opacityMod.Slice(1, opacityMod.Length - 2);
                        if (innerOp.Length > 0 && innerOp[innerOp.Length - 1] == '%')
                        {
                            innerOp = innerOp.Slice(0, innerOp.Length - 1); // remove %
                        }
                        
                        // Parse opacity modifier as a float
                        if (double.TryParse(innerOp, NumberStyles.Any, CultureInfo.InvariantCulture, out double opNum))
                        {
                            parsedOpacity = (float)(opNum > 1 ? opNum / 100.0 : opNum);
                        }
                    }
                    else
                    {
                        string opacityModStr = opacityMod.ToString();
                        if (DefaultTheme.Opacity.TryGetValue(opacityModStr, out string themeOp))
                        {
                            if (float.TryParse(themeOp, NumberStyles.Any, CultureInfo.InvariantCulture, out float themeAlpha))
                            {
                                parsedOpacity = themeAlpha;
                            }
                        }
                    }

                    if (parsedOpacity.HasValue)
                    {
                        // Pass float directly
                        return ApplyOpacity(colorHex, parsedOpacity.Value);
                    }
                }
            }
            
            // 3. Strict Generic Fractions (e.g., w-1/2 -> 50%)
            if (!IsColorProperty && slashIndex != -1)
            {
                var baseKey = suffix.Slice(0, slashIndex);
                var modStr = suffix.Slice(slashIndex + 1);

                if (double.TryParse(baseKey, NumberStyles.Any, CultureInfo.InvariantCulture, out double n) &&
                    double.TryParse(modStr, NumberStyles.Any, CultureInfo.InvariantCulture, out double d) && d != 0)
                {
                    // Percentage string formatting
                    Span<char> buf = stackalloc char[32];
                    if ((n / d * 100).TryFormat(buf, out int charsWritten, "0.######", CultureInfo.InvariantCulture))
                    {
                        buf[charsWritten] = '%';
                        return buf.Slice(0, charsWritten + 1).ToString();
                    }
                    return (n / d * 100).ToString("0.######", CultureInfo.InvariantCulture) + "%";
                }
            }

            // 4. Standard Theme Dictionary Lookup (e.g., "500", "xl", "red-500")
            string suffixString = suffix.ToString();

            // Context-aware theme lookup: returns actual color value (s&box doesn't support CSS var())
            if (IsColorProperty && ThemeParser.CurrentColors != null && ThemeParser.CurrentColors.TryGetValue(suffixString, out string themeColor))
            {
                return themeColor;
            }

            if (ThemeOverride != null && ThemeOverride.TryGetValue(suffixString, out string themeOverrideVal))
            {
                return themeOverrideVal;
            }

            if (Theme != null && Theme.TryGetValue(suffixString, out string themeValue))
            {
                return themeValue;
            }

            // 5. Tailbox JIT Fallback (Numeric scaling/parsing) 
            // If the user typed "18", "23" or "3.5" and it's not in the dictionary
            if (!IsColorProperty && suffix.Length > 0 && char.IsDigit(suffix[0]))
            {
                if (double.TryParse(suffixString, NumberStyles.Any, CultureInfo.InvariantCulture, out double parsedVal))
                {
                    if (NumericMultiplier.HasValue)
                    {
                        double scaledValue = parsedVal * NumericMultiplier.Value;
                        string unit = NumericUnit ?? string.Empty;
                        
                        Span<char> buf = stackalloc char[32];
                        if (scaledValue.TryFormat(buf, out int written, "0.######", CultureInfo.InvariantCulture))
                        {
                            if (unit.Length > 0)
                            {
                                unit.AsSpan().CopyTo(buf.Slice(written));
                                written += unit.Length;
                            }
                            return buf.Slice(0, written).ToString();
                        }
                        return scaledValue.ToString("0.######", CultureInfo.InvariantCulture) + unit;
                    }
                    else
                    {
                        // Plugins that don't scale (like z-index, line-clamp) return the raw number verbatim.
                        return suffixString;
                    }
                }
            }

            return null;
        }

        private string ParseArbitraryValue(ReadOnlySpan<char> val)
        {
            int len = val.Length - 2;
            if (len <= 0) return string.Empty;
            
            // Stack allocation for typical values (< 128 chars)
            if (len < 128)
            {
                Span<char> buffer = stackalloc char[len];
                for (int i = 0; i < len; i++)
                {
                    char c = val[i + 1];
                    buffer[i] = c == '_' ? ' ' : c; // _ to space support
                }
                return buffer.ToString();
            }
            
            // Heap fallback
            char[] arr = new char[len];
            for (int i = 0; i < len; i++)
            {
                char c = val[i + 1];
                arr[i] = c == '_' ? ' ' : c;
            }
            return new string(arr);
        }

        private string ApplyOpacity(string color, float alpha)
        {
            if (string.IsNullOrEmpty(color)) return color;

            // Path 1: Hex colors (#rgb, #rrggbb) — append alpha hex digits
            if (color[0] == '#')
            {
                int alphaInt = (int)Math.Round(alpha * 255);
                char h1 = GetHexChar((alphaInt >> 4) & 0x0F);
                char h2 = GetHexChar(alphaInt & 0x0F);

                if (color.Length == 7) 
                {
                    Span<char> dest = stackalloc char[9];
                    color.AsSpan().CopyTo(dest);
                    dest[7] = h1;
                    dest[8] = h2;
                    return dest.ToString();
                }
                
                if (color.Length == 4) 
                {
                    Span<char> dest = stackalloc char[5];
                    color.AsSpan().CopyTo(dest);
                    dest[4] = h1;
                    return dest.ToString();
                }
            }

            // Path 2: rgb(r, g, b) → rgba(r, g, b, alpha)
            if (color.Length > 5 && color[0] == 'r' && color[1] == 'g' && color[2] == 'b' && color[3] == '(')
            {
                // Find closing paren
                int closeIdx = color.LastIndexOf(')');
                if (closeIdx > 4)
                {
                    // Extract "r, g, b" from "rgb(r, g, b)"
                    ReadOnlySpan<char> inner = color.AsSpan(4, closeIdx - 4);
                    
                    // Format alpha as string (e.g. 0.2, 0.5, 0.75)
                    Span<char> alphaBuf = stackalloc char[8];
                    if (!((double)alpha).TryFormat(alphaBuf, out int alphaLen, "0.##", CultureInfo.InvariantCulture))
                    {
                        return color;
                    }

                    // Build "rgba(r, g, b, 0.2)" with minimal allocation
                    // "rgba(" + inner + ", " + alpha + ")"
                    int totalLen = 5 + inner.Length + 2 + alphaLen + 1;
                    Span<char> dest = stackalloc char[totalLen];
                    int pos = 0;
                    
                    "rgba(".AsSpan().CopyTo(dest.Slice(pos)); pos += 5;
                    inner.CopyTo(dest.Slice(pos)); pos += inner.Length;
                    ", ".AsSpan().CopyTo(dest.Slice(pos)); pos += 2;
                    alphaBuf.Slice(0, alphaLen).CopyTo(dest.Slice(pos)); pos += alphaLen;
                    dest[pos++] = ')';
                    
                    return dest.Slice(0, pos).ToString();
                }
            }

            return color;
        }

        [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
        private static char GetHexChar(int value)
        {
            return (char)(value < 10 ? value + '0' : value - 10 + 'A');
        }
    }
}
