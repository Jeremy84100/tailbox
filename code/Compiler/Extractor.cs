using System;
using System.Collections.Generic;
using System.Collections.Concurrent;
using System.Runtime.CompilerServices;

namespace Tailbox.Compiler
{
    /// <summary>
    /// A high-performance, thread-safe scanner for extracting Tailbox utility classes from source code.
    /// Utilizes a lock-free string pool to minimize allocations on duplicate classes.
    /// </summary>
    public static class Extractor
    {
        private static readonly ulong _disallowedMask0;
        private static readonly ulong _disallowedMask1;
        private static readonly ulong _punctEndMask0;
        private static readonly ulong _punctEndMask1;
        private static readonly ulong _punctStartMask0;
        private static readonly ulong _punctStartMask1;

        private static readonly string[] _stringPool = new string[8192];

        static Extractor()
        {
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
        /// Retrieves a string from the pool or creates a new one if it doesn't exist.
        /// Helps reduce memory allocations by recycling existing string objects.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private static string GetPooledString(ReadOnlySpan<char> span)
        {
            uint hash = 2166136261;
            for (int j = 0; j < span.Length; j++)
            {
                hash ^= span[j];
                hash *= 16777619;
            }

            int index = (int)(hash & 8191);
            string cached = _stringPool[index];

            if (cached != null && span.SequenceEqual(cached.AsSpan()))
            {
                return cached;
            }

            string newStr = span.ToString();
            _stringPool[index] = newStr; 
            
            return newStr;
        }

        public static HashSet<string> ExtractClasses(string content)
        {
            var classes = new HashSet<string>(128);
            ExtractClassesInto(content, classes);
            return classes;
        }

        /// <summary>
        /// Extracts classes in parallel to a concurrent dictionary.
        /// This is the preferred method for high-performance project-wide scans.
        /// </summary>
        public static void ExtractClassesConcurrent(string content, ConcurrentDictionary<string, byte> targetSet)
        {
            if (string.IsNullOrWhiteSpace(content)) return;

            ReadOnlySpan<char> span = content.AsSpan();
            int i = 0;

            while (ExtractNext(span, ref i, out ReadOnlySpan<char> classSpan))
            {
                targetSet.TryAdd(GetPooledString(classSpan), 1);
            }
        }

        /// <summary>
        /// Extracts classes into a standard HashSet. Useful for single-threaded or simpler scan scenarios.
        /// </summary>
        public static void ExtractClassesInto(string content, HashSet<string> targetSet)
        {
            if (string.IsNullOrWhiteSpace(content)) return;

            ReadOnlySpan<char> span = content.AsSpan();
            int i = 0;

            while (ExtractNext(span, ref i, out ReadOnlySpan<char> classSpan))
            {
                targetSet.Add(GetPooledString(classSpan));
            }
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private static bool ExtractNext(ReadOnlySpan<char> span, ref int i, out ReadOnlySpan<char> result)
        {
            int length = span.Length;

            while (i < length)
            {
                char c = span[i];

                if (IsValidStart(c))
                {
                    int start = i;
                    int depth = 0;
                    bool inString = false;
                    char stringChar = '\0';

                    while (i < length)
                    {
                        char current = span[i];

                        if (inString)
                        {
                            if (current == stringChar || current == '\n' || current == '\r') inString = false;
                            i++; continue;
                        }

                        if (depth > 0)
                        {
                            if (current == '\'' || current == '"' || current == '`')
                            {
                                inString = true;
                                stringChar = current;
                            }
                            else if (current == '[') depth++;
                            else if (current == ']') depth--;
                            i++; continue;
                        }

                        if (current == '[')
                        {
                            depth++;
                            i++; continue;
                        }

                        if (!IsAllowedClassCharacter(current)) break;
                        i++;
                    }

                    int end = i;
                    
                    if (i < length) i++; 

                    while (end > start && IsPunctuationEnd(span[end - 1])) end--;
                    while (start < end && IsPunctuationStart(span[start])) start++;

                    int len = end - start;
                    
                    if (len > 0 && len < 256 && IsValidStart(span[start]))
                    {
                        result = span.Slice(start, len);
                        return true;
                    }
                }
                else
                {
                    i++;
                }
            }

            result = default;
            return false;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private static bool IsPunctuationEnd(char c)
        {
            if (c >= 128) return false;
            ulong mask = (c < 64) ? _punctEndMask0 : _punctEndMask1;
            return (mask & (1UL << (c & 63))) != 0;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private static bool IsPunctuationStart(char c)
        {
            if (c >= 128) return false;
            ulong mask = (c < 64) ? _punctStartMask0 : _punctStartMask1;
            return (mask & (1UL << (c & 63))) != 0;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private static bool IsValidStart(char c)
        {
            if (c >= 'a' && c <= 'z') return true;
            if (c == '-' || c == '!' || c == '@' || c == '_') return true;
            if (c >= '0' && c <= '9') return true;
            if (c >= 'A' && c <= 'Z') return true;
            return false;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private static bool IsAllowedClassCharacter(char c)
        {
            if (c >= 128) return true;
            ulong mask = (c < 64) ? _disallowedMask0 : _disallowedMask1;
            return (mask & (1UL << (c & 63))) == 0;
        }
    }
}