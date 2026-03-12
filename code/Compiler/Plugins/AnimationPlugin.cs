using System;
using System.Collections.Generic;

namespace Tailbox.Compiler.Plugins
{
    public sealed class AnimationPlugin : ICompilerPlugin
    {
        public string Name => "animation";

        public string Parse(string utility)
        {
            if (string.IsNullOrEmpty(utility) || utility.Length < 9) 
                return null;

            ReadOnlySpan<char> span = utility.AsSpan();
            bool important = false;

            if (span[0] == '!')
            {
                important = true;
                span = span.Slice(1);
                if (span.Length < 9) return null;
            }

            if (span[0] != 'a' || !span.StartsWith("animate-")) return null;
            
            ReadOnlySpan<char> suffix = span.Slice(8);
            string importantSuffix = important ? " !important;" : ";";

            if (suffix.Length >= 2 && suffix[0] == '[' && suffix[suffix.Length - 1] == ']')
            {
                ReadOnlySpan<char> inner = suffix.Slice(1, suffix.Length - 2);
                int underscores = inner.IndexOf('_');
                
                if (underscores == -1)
                {
                    return string.Concat("animation: ", inner, importantSuffix);
                }

                Span<char> replaced = stackalloc char[inner.Length];
                for (int i = 0; i < inner.Length; i++)
                {
                    replaced[i] = inner[i] == '_' ? ' ' : inner[i];
                }
                return string.Concat("animation: ", replaced, importantSuffix);
            }

            switch (suffix)
            {
                case "spin": return important ? "animation: spin 1s linear infinite !important;" : "animation: spin 1s linear infinite;";
                case "ping": return important ? "animation: ping 1s cubic-bezier(0, 0, 0.2, 1) infinite !important;" : "animation: ping 1s cubic-bezier(0, 0, 0.2, 1) infinite;";
                case "pulse": return important ? "animation: pulse 2s cubic-bezier(0.4, 0, 0.6, 1) infinite !important;" : "animation: pulse 2s cubic-bezier(0.4, 0, 0.6, 1) infinite;";
                case "bounce": return important ? "animation: bounce 1s infinite !important;" : "animation: bounce 1s infinite;";
            }

            string suffixString = suffix.ToString();
            if (DefaultTheme.Animation.TryGetValue(suffixString, out string themeVal))
            {
                return string.Concat("animation: ", themeVal, importantSuffix);
            }

            if (suffix.StartsWith("delay-") && suffix.Length > 6)
            {
                ReadOnlySpan<char> delaySuffix = suffix.Slice(6);
                string delayValue = ResolveAndCleanTimeValue(delaySuffix);
                if (delayValue != null) return string.Concat("animation-delay: ", delayValue, importantSuffix);
            }

            if (suffix.StartsWith("duration-") && suffix.Length > 9)
            {
                ReadOnlySpan<char> durationSuffix = suffix.Slice(9);
                string durationValue = ResolveAndCleanTimeValue(durationSuffix);
                if (durationValue != null) return string.Concat("animation-duration: ", durationValue, importantSuffix);
            }

            return null;
        }

        private string ResolveAndCleanTimeValue(ReadOnlySpan<char> key)
        {
            if (key.Length >= 2 && key[0] == '[' && key[key.Length - 1] == ']')
            {
                return CleanTimeValue(key.Slice(1, key.Length - 2));
            }
            
            return CleanTimeValue(key);
        }

        private string CleanTimeValue(ReadOnlySpan<char> val)
        {
            if (val.EndsWith("ms")) 
            {
                ReadOnlySpan<char> msStr = val.Slice(0, val.Length - 2);
                if (float.TryParse(msStr, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float ms))
                {
                    return (ms / 1000f).ToString(System.Globalization.CultureInfo.InvariantCulture);
                }
            }
            if (val.EndsWith("s")) 
            {
                return val.Slice(0, val.Length - 1).ToString();
            }
            
            if (val.Contains('_'))
            {
                return val.ToString().Replace('_', ' ');
            }
            
            return val.ToString();
        }
    }
}
