using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Text;

namespace Tailbox.Compiler
{
    /// <summary>
    /// Represents the immutable result of a complex Tailbox utility class parsing operation.
    /// This structure holds all bits required to build a valid CSS rule.
    /// </summary>
    public readonly struct VariantResult : IEquatable<VariantResult>
    {
        public readonly string BaseUtility;
        public readonly string SelectorModifier;
        public readonly string ParentSelector;
        public readonly string MediaQuery;

        internal readonly uint Flags;

        public VariantResult(string baseUtility, string selectorModifier = "", string parentSelector = "", string mediaQuery = null, uint flags = 0)
        {
            BaseUtility = baseUtility;
            SelectorModifier = selectorModifier;
            ParentSelector = parentSelector;
            MediaQuery = mediaQuery;
            Flags = flags;
        }

        public bool Equals(VariantResult other) => Flags == other.Flags && BaseUtility == other.BaseUtility;
        public override bool Equals(object obj) => obj is VariantResult other && Equals(other);
        public override int GetHashCode() => HashCode.Combine(BaseUtility, Flags);
        public static bool operator ==(VariantResult left, VariantResult right) => left.Equals(right);
        public static bool operator !=(VariantResult left, VariantResult right) => !left.Equals(right);
    }

    public static class VariantManager
    {
        // ─── Cache ──────────────────────────────────────────────────────────────

        [ThreadStatic]
        private static Dictionary<int, CacheEntry> _cache;
        private static Dictionary<int, CacheEntry> Cache => _cache ??= new Dictionary<int, CacheEntry>(1024);

        private struct CacheEntry
        {
            public string Key;
            public VariantResult Result;
        }

        private static readonly Dictionary<int, string> _utilityPool = new(1024);
        private static readonly object _utilityLock = new();

        [Flags]
        public enum VariantType : uint
        {
            None = 0,
            
            // Native Pseudo-Classes (0-18)
            Hover = 1 << 0, Focus = 1 << 1, Active = 1 << 2, First = 1 << 3,
            Last = 1 << 4, OnlyChild = 1 << 5, Empty = 1 << 6, Even = 1 << 7,
            Odd = 1 << 8, Before = 1 << 9, After = 1 << 10,
            
            Disabled = 1 << 11, Placeholder = 1 << 12, FocusWithin = 1 << 13,
            FocusVisible = 1 << 14, Checked = 1 << 15, Open = 1 << 16,
            Invalid = 1 << 17, Required = 1 << 18,
            
            // Context/Parent Selectors (19-26)
            Dark = 1 << 19, Light = 1 << 20, 
            GroupHover = 1 << 21, GroupFocus = 1 << 22, GroupActive = 1 << 23, 
            PeerHover = 1 << 24, PeerFocus = 1 << 25, PeerActive = 1 << 26,
            
            Important = 1u << 30, Complex = 1u << 31
        }

        private const uint SelectorMask = 0x0007FFFF; // Bits 0-18
        private const uint ParentMask   = 0x07F80000; // Bits 19-26

        // ─── High Performance Parsing ───────────────────────────────────────────

        public static VariantResult ParseVariants(ReadOnlySpan<char> classToken)
        {
            if (classToken.IsEmpty) return new VariantResult(string.Empty);

            int tokenHash = GetSpanHash(classToken);
            var cache = Cache;
            if (cache.TryGetValue(tokenHash, out var entry) && classToken.SequenceEqual(entry.Key.AsSpan()))
                return entry.Result;

            int lastColon = FindLastColonSkipBrackets(classToken);
            ReadOnlySpan<char> utilityPart = lastColon == -1 ? classToken : classToken.Slice(lastColon + 1);
            
            uint flags = 0;
            
            // Handle !important (prefix or suffix)
            if (utilityPart.Length > 0 && utilityPart[0] == '!')
            {
                flags |= (uint)VariantType.Important;
                utilityPart = utilityPart.Slice(1);
            }
            else if (utilityPart.Length > 0 && utilityPart[^1] == '!')
            {
                flags |= (uint)VariantType.Important;
                utilityPart = utilityPart.Slice(0, utilityPart.Length - 1);
            }

            string pooledBase = GetPooledUtility(utilityPart);
            
            Span<char> selBuf = stackalloc char[256]; int selLen = 0;
            Span<char> prntBuf = stackalloc char[256]; int prntLen = 0;

            if (lastColon != -1)
            {
                var variantsPart = classToken.Slice(0, lastColon);
                int start = 0;
                int bracketLevel = 0;

                for (int i = 0; i <= variantsPart.Length; i++)
                {
                    if (i < variantsPart.Length)
                    {
                        if (variantsPart[i] == '[') bracketLevel++;
                        else if (variantsPart[i] == ']') bracketLevel--;
                    }

                    if (i == variantsPart.Length || (variantsPart[i] == ':' && bracketLevel == 0))
                    {
                        var variant = variantsPart.Slice(start, i - start);
                        if (variant.Length > 0)
                        {
                            int slashIdx = variant.IndexOf('/');
                            var cleanVariant = slashIdx == -1 ? variant : variant.Slice(0, slashIdx);

                            uint flag = (uint)GetVariantFlag(cleanVariant);
                            if (flag != 0) flags |= flag;
                            else ParseComplexVariant(variant, selBuf, ref selLen, prntBuf, ref prntLen);
                        }
                        start = i + 1;
                    }
                }
            }

            string selMod = ResolveModifierString(flags, selBuf, selLen);
            string prntSel = ResolveParentString(flags, prntBuf, prntLen);

            var finalResult = new VariantResult(pooledBase, selMod, prntSel, null, flags);
            cache[tokenHash] = new CacheEntry { Key = classToken.ToString(), Result = finalResult };
            return finalResult;
        }

        private static int FindLastColonSkipBrackets(ReadOnlySpan<char> span)
        {
            int bracketLevel = 0;
            for (int i = span.Length - 1; i >= 0; i--)
            {
                char c = span[i];
                if (c == ']') bracketLevel++;
                else if (c == '[') bracketLevel--;
                else if (c == ':' && bracketLevel == 0) return i;
            }
            return -1;
        }

        private static int GetSpanHash(ReadOnlySpan<char> span)
        {
            unchecked
            {
                int hash = 17;
                foreach (char c in span) hash = hash * 31 + c;
                return hash;
            }
        }

        private static string GetPooledUtility(ReadOnlySpan<char> utility)
        {
            int hash = GetSpanHash(utility);
            lock (_utilityLock)
            {
                if (_utilityPool.TryGetValue(hash, out var s)) return s;
                var newStr = utility.ToString();
                _utilityPool[hash] = newStr;
                return newStr;
            }
        }

        private static string ResolveModifierString(uint flags, ReadOnlySpan<char> custom, int customLen)
        {
            uint mFlags = flags & SelectorMask;
            if (mFlags == 0 && customLen == 0) return string.Empty;

            var sb = new StringBuilder();
            if ((mFlags & (uint)VariantType.Hover) != 0) sb.Append(":hover");
            if ((mFlags & (uint)VariantType.Focus) != 0) sb.Append(":focus");
            if ((mFlags & (uint)VariantType.Active) != 0) sb.Append(":active");
            if ((mFlags & (uint)VariantType.First) != 0) sb.Append(":first-child");
            if ((mFlags & (uint)VariantType.Last) != 0) sb.Append(":last-child");
            if ((mFlags & (uint)VariantType.OnlyChild) != 0) sb.Append(":only-child");
            if ((mFlags & (uint)VariantType.Empty) != 0) sb.Append(":empty");
            if ((mFlags & (uint)VariantType.Even) != 0) sb.Append(":nth-child(even)");
            if ((mFlags & (uint)VariantType.Odd) != 0) sb.Append(":nth-child(odd)");
            if ((mFlags & (uint)VariantType.Before) != 0) sb.Append("::before");
            if ((mFlags & (uint)VariantType.After) != 0) sb.Append("::after");
            
            if ((mFlags & (uint)VariantType.Disabled) != 0) sb.Append(".disabled");
            if ((mFlags & (uint)VariantType.Placeholder) != 0) sb.Append(".placeholder");
            if ((mFlags & (uint)VariantType.FocusWithin) != 0) sb.Append(".focus-within");
            if ((mFlags & (uint)VariantType.FocusVisible) != 0) sb.Append(".focus-visible");
            if ((mFlags & (uint)VariantType.Checked) != 0) sb.Append(".checked");
            if ((mFlags & (uint)VariantType.Open) != 0) sb.Append(".open");
            if ((mFlags & (uint)VariantType.Invalid) != 0) sb.Append(".invalid");
            if ((mFlags & (uint)VariantType.Required) != 0) sb.Append(".required");

            if (customLen > 0) sb.Append(custom.Slice(0, customLen));
            return sb.ToString();
        }

        private static string ResolveParentString(uint flags, ReadOnlySpan<char> custom, int customLen)
        {
            uint pFlags = flags & ParentMask;
            if (pFlags == 0 && customLen == 0) return string.Empty;

            var sb = new StringBuilder();
            if ((pFlags & (uint)VariantType.Dark) != 0) sb.Append(".dark ");
            if ((pFlags & (uint)VariantType.Light) != 0) sb.Append(".light ");
            if ((pFlags & (uint)VariantType.GroupHover) != 0) sb.Append(".group:hover ");
            if ((pFlags & (uint)VariantType.GroupFocus) != 0) sb.Append(".group:focus ");
            if ((pFlags & (uint)VariantType.GroupActive) != 0) sb.Append(".group:active ");
            if ((pFlags & (uint)VariantType.PeerHover) != 0) sb.Append(".peer:hover ~ ");
            if ((pFlags & (uint)VariantType.PeerFocus) != 0) sb.Append(".peer:focus ~ ");
            if ((pFlags & (uint)VariantType.PeerActive) != 0) sb.Append(".peer:active ~ ");

            if (customLen > 0) { sb.Append(custom.Slice(0, customLen)); sb.Append(" "); }
            return sb.ToString();
        }

        private static VariantType GetVariantFlag(ReadOnlySpan<char> v)
        {
            if (v.IsEmpty) return VariantType.None;

            return v[0] switch
            {
                'h' when v.SequenceEqual("hover".AsSpan()) => VariantType.Hover,
                'f' when v.SequenceEqual("focus".AsSpan()) => VariantType.Focus,
                'f' when v.SequenceEqual("focus-within".AsSpan()) => VariantType.FocusWithin,
                'f' when v.SequenceEqual("focus-visible".AsSpan()) => VariantType.FocusVisible,
                'f' when v.SequenceEqual("first".AsSpan()) => VariantType.First,
                'a' when v.SequenceEqual("active".AsSpan()) => VariantType.Active,
                'a' when v.SequenceEqual("after".AsSpan()) => VariantType.After,
                'd' when v.SequenceEqual("dark".AsSpan()) => VariantType.Dark,
                'd' when v.SequenceEqual("disabled".AsSpan()) => VariantType.Disabled,
                'l' when v.SequenceEqual("light".AsSpan()) => VariantType.Light,
                'l' when v.SequenceEqual("last".AsSpan()) => VariantType.Last,
                'g' when v.SequenceEqual("group-hover".AsSpan()) => VariantType.GroupHover,
                'g' when v.SequenceEqual("group-focus".AsSpan()) => VariantType.GroupFocus,
                'g' when v.SequenceEqual("group-active".AsSpan()) => VariantType.GroupActive,
                'p' when v.SequenceEqual("peer-hover".AsSpan()) => VariantType.PeerHover,
                'p' when v.SequenceEqual("peer-focus".AsSpan()) => VariantType.PeerFocus,
                'p' when v.SequenceEqual("peer-active".AsSpan()) => VariantType.PeerActive,
                'p' when v.SequenceEqual("placeholder".AsSpan()) => VariantType.Placeholder,
                'o' when v.SequenceEqual("only".AsSpan()) => VariantType.OnlyChild,
                'o' when v.SequenceEqual("odd".AsSpan()) => VariantType.Odd,
                'o' when v.SequenceEqual("open".AsSpan()) => VariantType.Open,
                'e' when v.SequenceEqual("even".AsSpan()) => VariantType.Even,
                'e' when v.SequenceEqual("empty".AsSpan()) => VariantType.Empty,
                'b' when v.SequenceEqual("before".AsSpan()) => VariantType.Before,
                'c' when v.SequenceEqual("checked".AsSpan()) => VariantType.Checked,
                'r' when v.SequenceEqual("required".AsSpan()) => VariantType.Required,
                'i' when v.SequenceEqual("invalid".AsSpan()) => VariantType.Invalid,
                _ => VariantType.None
            };
        }

        private static void ParseComplexVariant(ReadOnlySpan<char> variant, Span<char> selBuf, ref int selLen, Span<char> prntBuf, ref int prntLen)
        {
            if (variant.Length < 4) return;

            // [custom-selector]
            if (variant[0] == '[' && variant[variant.Length-1] == ']')
            {
                AppendTo(selBuf, ref selLen, variant.Slice(1, variant.Length - 2));
                return;
            }

            // data-[state=active], aria-[checked=true], etc.
            if (variant.StartsWith("data-".AsSpan()) || variant.StartsWith("aria-".AsSpan()) || variant.StartsWith("group-".AsSpan()) || variant.StartsWith("peer-".AsSpan()) || variant.StartsWith("in-".AsSpan()))
            {
                bool isGroup = variant.StartsWith("group-".AsSpan());
                bool isPeer = variant.StartsWith("peer-".AsSpan());
                bool isIn = variant.StartsWith("in-".AsSpan());
                
                ReadOnlySpan<char> core = variant;
                if (isGroup) core = variant.Slice(6);
                else if (isPeer) core = variant.Slice(5);
                else if (isIn) core = variant.Slice(3);

                int open = core.IndexOf('[');
                Span<char> target = (isGroup || isPeer || isIn) ? prntBuf : selBuf;
                ref int targetLen = ref (isGroup || isPeer || isIn) ? ref prntLen : ref selLen;

                if (isGroup) AppendTo(target, ref targetLen, ".group");
                else if (isPeer) AppendTo(target, ref targetLen, ".peer");

                if (open != -1 && core[core.Length-1] == ']')
                {
                    var attr = core.Slice(0, open);
                    var valPart = core.Slice(open + 1, core.Length - open - 2);
                    int eq = valPart.IndexOf('=');

                    AppendTo(target, ref targetLen, "[");
                    AppendTo(target, ref targetLen, attr);
                    if (eq != -1)
                    {
                        AppendTo(target, ref targetLen, "=\"");
                        AppendTo(target, ref targetLen, valPart.Slice(eq + 1));
                        AppendTo(target, ref targetLen, "\"]");
                    }
                    else
                    {
                        AppendTo(target, ref targetLen, "]");
                    }
                }
                else
                {
                    // Simple data-active -> [data-active]
                    AppendTo(target, ref targetLen, "[");
                    AppendTo(target, ref targetLen, core);
                    AppendTo(target, ref targetLen, "]");
                }

                if (isGroup || isPeer || isIn) AppendTo(target, ref targetLen, isPeer ? " ~ " : " ");
            }
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private static void AppendTo(Span<char> buffer, ref int length, string text)
        {
            if (length + text.Length > buffer.Length) return;
            text.AsSpan().CopyTo(buffer.Slice(length));
            length += text.Length;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private static void AppendTo(Span<char> buffer, ref int length, ReadOnlySpan<char> text)
        {
            if (length + text.Length > buffer.Length) return;
            text.CopyTo(buffer.Slice(length));
            length += text.Length;
        }
    }
}
