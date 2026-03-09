using System;
using System.Collections.Generic;

namespace Tailbox.Compiler
{
    /// <summary>
    /// Scanner for extracting Tailbox utility classes.
    /// </summary>
    public static class Extractor
    {
        // Character lookup masks
        private static readonly ulong _disallowedMask0;
        private static readonly ulong _disallowedMask1;
        private static readonly ulong _punctEndMask0;
        private static readonly ulong _punctEndMask1;
        private static readonly ulong _punctStartMask0;
        private static readonly ulong _punctStartMask1;

        static Extractor()
        {
            // Map bits for ASCII characters 0-127.
            ulong d0 = 0, d1 = 0;
            string disallowed = "\"'` \n\r\t<>=(){}];,+*";
            foreach (char c in disallowed)
            {
                if (c < 64) d0 |= (1UL << c);
                else d1 |= (1UL << (c & 63));
            }
            _disallowedMask0 = d0;
            _disallowedMask1 = d1;

            ulong e0 = 0, e1 = 0;
            string punctEnd = ".:,;)}\\";
            foreach (char c in punctEnd)
            {
                if (c < 64) e0 |= (1UL << c);
                else e1 |= (1UL << (c & 63));
            }
            _punctEndMask0 = e0;
            _punctEndMask1 = e1;

            ulong s0 = 0, s1 = 0;
            string punctStart = ".:";
            foreach (char c in punctStart)
            {
                if (c < 64) s0 |= (1UL << c);
                else s1 |= (1UL << (c & 63));
            }
            _punctStartMask0 = s0;
            _punctStartMask1 = s1;
        }

        /// <summary>
        /// Parses input content and extracts all potential Tailbox CSS classes.
        /// </summary>
        public static HashSet<string> ExtractClasses(string content)
        {
            var classes = new HashSet<string>(128);
            if (string.IsNullOrWhiteSpace(content)) return classes;

            ReadOnlySpan<char> span = content.AsSpan();
            int length = span.Length;
            int i = 0;

            while (i < length)
            {
                char c = span[i];

                // Locate token start (letter, digit, -, !, @, _)
                if (IsValidStart(c))
                {
                    int start = i;
                    int depth = 0;
                    bool inString = false;
                    char stringChar = '\0';

                    while (i < length)
                    {
                        char current = span[i];

                        // Inside quoted string within arbitrary value brackets (e.g., bg-[url('...')])
                        if (inString)
                        {
                            if (current == stringChar)
                            {
                                inString = false;
                            }
                            // Fallback: reset state on newline if quote is unclosed.
                            else if (current == '\n' || current == '\r')
                            {
                                inString = false;
                            }
                            i++;
                            continue;
                        }

                        // Inside standard arbitrary value brackets: [ ]
                        if (depth > 0)
                        {
                            if (current == '\'' || current == '"' || current == '`')
                            {
                                inString = true;
                                stringChar = current;
                            }
                            else if (current == '[')
                            {
                                depth++;
                            }
                            else if (current == ']')
                            {
                                depth--;
                            }
                            i++;
                            continue;
                        }

                        // depth == 0
                        if (current == '[')
                        {
                            depth++;
                            i++;
                            continue;
                        }

                        // Delimiter encountered; terminate current word.
                        if (!IsAllowedClassCharacter(current))
                        {
                            break;
                        }

                        i++;
                    }

                    // Isolate word bounds.
                    int end = i;

                    while (end > start && IsPunctuationEnd(span[end - 1]))
                    {
                        end--;
                    }
                    while (start < end && IsPunctuationStart(span[start]))
                    {
                        start++;
                    }

                    int len = end - start;
                    if (len > 0)
                    {
                        char firstChar = span[start];
                        if (IsValidStart(firstChar))
                        {
                            classes.Add(span.Slice(start, len).ToString());
                        }
                    }
                }
                else
                {
                    i++;
                }
            }

            return classes;
        }

        private static bool IsPunctuationEnd(char c)
        {
            if (c >= 128) return false;
            ulong mask = (c < 64) ? _punctEndMask0 : _punctEndMask1;
            return (mask & (1UL << (c & 63))) != 0;
        }

        private static bool IsPunctuationStart(char c)
        {
            if (c >= 128) return false;
            ulong mask = (c < 64) ? _punctStartMask0 : _punctStartMask1;
            return (mask & (1UL << (c & 63))) != 0;
        }

        private static bool IsValidStart(char c)
        {
            // Limit to ASCII (A-Z, a-z, 0-9) + utility prefixes.
            return (c >= 'a' && c <= 'z') || 
                   (c >= 'A' && c <= 'Z') || 
                   (c >= '0' && c <= '9') || 
                   c == '-' || c == '!' || c == '@' || c == '_';
        }

        private static bool IsAllowedClassCharacter(char c)
        {
            if (c >= 128) return true;
            ulong mask = (c < 64) ? _disallowedMask0 : _disallowedMask1;
            return (mask & (1UL << (c & 63))) == 0;
        }
    }
}
