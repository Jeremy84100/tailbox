using System;
using System.Collections.Generic;

namespace Tailbox.Compiler.Plugins
{
    public sealed class BoxShadowPlugin : ICompilerPlugin
    {
        public string Name => "boxShadow";

        public string Parse(string utility)
        {
            if (string.IsNullOrEmpty(utility) || utility.Length < 6)
                return null;
                
            ReadOnlySpan<char> span = utility.AsSpan();
            bool important = false;

            if (span[0] == '!')
            {
                important = true;
                span = span.Slice(1);
                if (span.Length < 6) return null;
            }

            if (span[0] != 's' || !span.StartsWith("shadow"))
                return null;

            ReadOnlySpan<char> suffix = span.Slice(6);
            string importantSuffix = important ? " !important;" : ";";

            if (suffix.Length == 0)
            {
                if (DefaultTheme.BoxShadow.TryGetValue("DEFAULT", out string defaultVal))
                {
                    return string.Concat("box-shadow: ", defaultVal.Replace("var(--tw-shadow)", "").Trim(), importantSuffix);
                }
                return null;
            }

            if (suffix[0] == '-')
            {
                ReadOnlySpan<char> key = suffix.Slice(1);
                
                if (key.Length >= 2 && key[0] == '[' && key[key.Length - 1] == ']')
                {
                    ReadOnlySpan<char> inner = key.Slice(1, key.Length - 2);
                    if (inner.Contains('_'))
                    {
                        Span<char> replaced = stackalloc char[inner.Length];
                        for (int i = 0; i < inner.Length; i++)
                        {
                            replaced[i] = inner[i] == '_' ? ' ' : inner[i];
                        }
                        return string.Concat("box-shadow: ", replaced, importantSuffix);
                    }
                    return string.Concat("box-shadow: ", inner, importantSuffix);
                }
                
                string keyStr = key.ToString();
                if (DefaultTheme.BoxShadow.TryGetValue(keyStr, out string val))
                {
                    return string.Concat("box-shadow: ", val.Replace("var(--tw-shadow)", "").Trim(), importantSuffix);
                }
            }

            return null;
        }
    }
}
