using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;

namespace Tailbox.Compiler
{
    /// <summary>
    /// Represents the immutable result of a complex Tailbox utility class parsing operation.
    /// This structure holds all bits required to build a valid CSS rule.
    /// </summary>
    /// <remarks>
    /// This is a readonly struct to ensure it can be passed by value efficiently and remains
    /// thread-safe. It is the primary output of the <see cref="VariantManager"/>.
    /// </remarks>
    public readonly struct VariantResult : IEquatable<VariantResult>
    {
        public readonly string BaseUtility;
        public readonly string SelectorModifier;
        public readonly string ParentSelector;
        public readonly string MediaQuery;

        // Internal flags for fast logic check inside the engine without string comparisons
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
        // ─── Static String Pool (Zero-Allocation for common bits) ────────────────

        private static readonly string[] _modifierPool = new string[32];
        private static readonly string[] _parentPool = new string[32];
        
        // We also pool the BaseUtility strings to ensure "bg-red-500" is the SAME object 
        // across all variants, saving massive amounts of memory.
        private static readonly Dictionary<int, string> _utilityPool = new(512);
        private static readonly object _utilityLock = new();

        static VariantManager()
        {
            // Pre-fill pools for common single variants
            _modifierPool[(int)Log2(1 << 0)] = ":hover";
            _modifierPool[(int)Log2(1 << 1)] = ":focus";
            _modifierPool[(int)Log2(1 << 2)] = ":active";
            _modifierPool[(int)Log2(1 << 3)] = ":first-child";
            _modifierPool[(int)Log2(1 << 4)] = ":last-child";
            _modifierPool[(int)Log2(1 << 11)] = ".disabled";

            _parentPool[(int)Log2(1 << 19)] = ".dark ";
            _parentPool[(int)Log2(1 << 20)] = ".light ";
            _parentPool[(int)Log2(1 << 21)] = ".group:hover ";
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private static int Log2(uint v) => System.Numerics.BitOperations.Log2(v);

        // ─── Cache ──────────────────────────────────────────────────────────────

        [ThreadStatic]
        private static Dictionary<int, CacheEntry> _cache;
        private static Dictionary<int, CacheEntry> Cache => _cache ??= new Dictionary<int, CacheEntry>(512);

        private struct CacheEntry
        {
            public string Key;
            public VariantResult Result;
        }

        [Flags]
        public enum VariantType : uint
        {
            None = 0,
            Hover = 1 << 0, Focus = 1 << 1, Active = 1 << 2, First = 1 << 3,
            Last = 1 << 4, OnlyChild = 1 << 5, Empty = 1 << 6, Even = 1 << 7,
            Odd = 1 << 8, Before = 1 << 9, After = 1 << 10,
            Disabled = 1 << 11, Placeholder = 1 << 12, FocusWithin = 1 << 13,
            FocusVisible = 1 << 14, Checked = 1 << 15, Open = 1 << 16,
            Invalid = 1 << 17, Required = 1 << 18,
            Dark = 1 << 19, Light = 1 << 20, GroupHover = 1 << 21,
            GroupFocus = 1 << 22, GroupActive = 1 << 23, PeerHover = 1 << 24,
            PeerFocus = 1 << 25, PeerActive = 1 << 26
        }

        // ─── High Performance Parsing ───────────────────────────────────────────

        public static VariantResult ParseVariants(ReadOnlySpan<char> classToken)
        {
            if (classToken.IsEmpty) return new VariantResult(string.Empty);

            // 1. Check Cache (Zero allocations)
            int tokenHash = string.GetHashCode(classToken);
            var cache = Cache;
            if (cache.TryGetValue(tokenHash, out var entry) && classToken.SequenceEqual(entry.Key.AsSpan()))
                return entry.Result;

            // 2. Locate Base Utility (Back-to-Front scan)
            int lastColon = classToken.LastIndexOf(':');
            if (lastColon == -1)
            {
                string baseUtility = GetPooledUtility(classToken);
                var res = new VariantResult(baseUtility);
                cache[tokenHash] = new CacheEntry { Key = baseUtility, Result = res };
                return res;
            }

            // 3. Extract Base Utility String (Pooled)
            string pooledBase = GetPooledUtility(classToken.Slice(lastColon + 1));
            
            // 4. Parse Variants (Single Pass)
            uint flags = 0;
            var variantsPart = classToken.Slice(0, lastColon);
            
            // Stack buffers for complex stuff (data-*, aria-*)
            Span<char> selBuf = stackalloc char[64]; int selLen = 0;
            Span<char> prntBuf = stackalloc char[64]; int prntLen = 0;

            while (variantsPart.Length > 0)
            {
                int nextColon = variantsPart.IndexOf(':');
                ReadOnlySpan<char> variant = nextColon == -1 ? variantsPart : variantsPart.Slice(0, nextColon);
                
                uint flag = (uint)GetVariantFlag(variant);
                if (flag != 0) flags |= flag;
                else ParseComplexVariant(variant, selBuf, ref selLen, prntBuf, ref prntLen);

                if (nextColon == -1) break;
                variantsPart = variantsPart.Slice(nextColon + 1);
            }

            // 5. Build Result (Optimized String Selection)
            string selMod = ResolveModifierString(flags, selBuf, selLen);
            string prntSel = ResolveParentString(flags, prntBuf, prntLen);

            var finalResult = new VariantResult(pooledBase, selMod, prntSel, null, flags);
            cache[tokenHash] = new CacheEntry { Key = classToken.ToString(), Result = finalResult };
            return finalResult;
        }

        private static string GetPooledUtility(ReadOnlySpan<char> utility)
        {
            int hash = string.GetHashCode(utility);
            lock (_utilityLock)
            {
                if (_utilityPool.TryGetValue(hash, out var s)) return s;
                var newStr = utility.ToString();
                _utilityPool[hash] = newStr;
                return newStr;
            }
        }

        private static readonly Dictionary<uint, string> _compoundModifierCache = new();
        private static readonly Dictionary<uint, string> _compoundParentCache = new();
        private static readonly object _compoundLock = new();

        private static string ResolveModifierString(uint flags, ReadOnlySpan<char> custom, int customLen)
        {
            // 1. Single flag pool path (fastest)
            if (customLen == 0 && System.Numerics.BitOperations.PopCount(flags & 0x7FFFF) == 1)
            {
                int index = Log2(flags & 0x7FFFF);
                if (index < _modifierPool.Length && _modifierPool[index] != null)
                    return _modifierPool[index];
            }

            // 2. Compound cache path (no custom selector)
            if (customLen == 0)
            {
                uint mFlags = flags & 0x7FFFF;
                lock (_compoundLock)
                {
                    if (_compoundModifierCache.TryGetValue(mFlags, out var cached)) return cached;
                    
                    var sb = new System.Text.StringBuilder();
                    if ((mFlags & (uint)VariantType.Hover) != 0) sb.Append(":hover");
                    if ((mFlags & (uint)VariantType.Focus) != 0) sb.Append(":focus");
                    if ((mFlags & (uint)VariantType.Active) != 0) sb.Append(":active");
                    if ((mFlags & (uint)VariantType.First) != 0) sb.Append(":first-child");
                    if ((mFlags & (uint)VariantType.Last) != 0) sb.Append(":last-child");
                    if ((mFlags & (uint)VariantType.Disabled) != 0) sb.Append(".disabled");
                    
                    var result = sb.ToString();
                    _compoundModifierCache[mFlags] = result;
                    return result;
                }
            }

            // 3. Fallback for custom selectors (rare)
            var sbCustom = new System.Text.StringBuilder();
            if ((flags & (uint)VariantType.Hover) != 0) sbCustom.Append(":hover");
            if ((flags & (uint)VariantType.Focus) != 0) sbCustom.Append(":focus");
            if ((flags & (uint)VariantType.Active) != 0) sbCustom.Append(":active");
            if ((flags & (uint)VariantType.First) != 0) sbCustom.Append(":first-child");
            if ((flags & (uint)VariantType.Last) != 0) sbCustom.Append(":last-child");
            if (customLen > 0) sbCustom.Append(custom.Slice(0, customLen));
            return sbCustom.ToString();
        }

        private static string ResolveParentString(uint flags, ReadOnlySpan<char> custom, int customLen)
        {
            uint pFlags = flags & 0xFFF80000;
            if (customLen == 0 && System.Numerics.BitOperations.PopCount(pFlags) == 1)
            {
                int index = Log2(pFlags);
                if (index < _parentPool.Length && _parentPool[index] != null)
                    return _parentPool[index];
            }

            if (customLen == 0 && pFlags != 0)
            {
                lock (_compoundLock)
                {
                    if (_compoundParentCache.TryGetValue(pFlags, out var cached)) return cached;

                    var sb = new System.Text.StringBuilder();
                    if ((pFlags & (uint)VariantType.Dark) != 0) sb.Append(".dark ");
                    if ((pFlags & (uint)VariantType.Light) != 0) sb.Append(".light ");
                    if ((pFlags & (uint)VariantType.GroupHover) != 0) sb.Append(".group:hover ");
                    if ((pFlags & (uint)VariantType.GroupFocus) != 0) sb.Append(".group:focus ");
                    if ((pFlags & (uint)VariantType.GroupActive) != 0) sb.Append(".group:active ");
                    
                    var result = sb.ToString();
                    _compoundParentCache[pFlags] = result;
                    return result;
                }
            }

            var sbCustom = new System.Text.StringBuilder();
            if ((flags & (uint)VariantType.Dark) != 0) sbCustom.Append(".dark ");
            if ((flags & (uint)VariantType.Light) != 0) sbCustom.Append(".light ");
            if ((flags & (uint)VariantType.GroupHover) != 0) sbCustom.Append(".group:hover ");
            if (customLen > 0) { sbCustom.Append(custom.Slice(0, customLen)); sbCustom.Append(" "); }
            return sbCustom.ToString();
        }

        private static VariantType GetVariantFlag(ReadOnlySpan<char> v)
        {
            if (v.Length < 4) return VariantType.None;

            return v[0] switch
            {
                'h' when v.SequenceEqual("hover") => VariantType.Hover,
                'f' when v.SequenceEqual("focus") => VariantType.Focus,
                'f' when v.SequenceEqual("focus-within") => VariantType.FocusWithin,
                'f' when v.SequenceEqual("focus-visible") => VariantType.FocusVisible,
                'a' when v.SequenceEqual("active") => VariantType.Active,
                'd' when v.SequenceEqual("dark") => VariantType.Dark,
                'd' when v.SequenceEqual("disabled") => VariantType.Disabled,
                'l' when v.SequenceEqual("light") => VariantType.Light,
                'l' when v.SequenceEqual("last") => VariantType.Last,
                'g' when v.SequenceEqual("group-hover") => VariantType.GroupHover,
                'g' when v.SequenceEqual("group-focus") => VariantType.GroupFocus,
                'g' when v.SequenceEqual("group-active") => VariantType.GroupActive,
                'p' when v.SequenceEqual("peer-hover") => VariantType.PeerHover,
                'p' when v.SequenceEqual("peer-focus") => VariantType.PeerFocus,
                'p' when v.SequenceEqual("peer-active") => VariantType.PeerActive,
                'f' when v.SequenceEqual("first") => VariantType.First,
                'o' when v.SequenceEqual("only") => VariantType.OnlyChild,
                'e' when v.SequenceEqual("even") => VariantType.Even,
                'o' when v.SequenceEqual("odd") => VariantType.Odd,
                'b' when v.SequenceEqual("before") => VariantType.Before,
                'a' when v.SequenceEqual("after") => VariantType.After,
                'c' when v.SequenceEqual("checked") => VariantType.Checked,
                'r' when v.SequenceEqual("required") => VariantType.Required,
                'i' when v.SequenceEqual("invalid") => VariantType.Invalid,
                _ => VariantType.None
            };
        }

        private static void ParseComplexVariant(ReadOnlySpan<char> variant, Span<char> selBuf, ref int selLen, Span<char> prntBuf, ref int prntLen)
        {
            // Handle [custom-selector]
            if (variant.StartsWith("[") && variant.EndsWith("]"))
            {
                var content = variant.Slice(1, variant.Length - 2);
                AppendTo(selBuf, ref selLen, content);
                return;
            }

            // Handle data-[state=active] or aria-[checked=true]
            if (variant.StartsWith("data-") || variant.StartsWith("aria-"))
            {
                int openBracket = variant.IndexOf('[');
                if (openBracket != -1 && variant.EndsWith("]"))
                {
                    var attr = variant.Slice(0, openBracket);
                    var val = variant.Slice(openBracket + 1, variant.Length - openBracket - 2);
                    
                    AppendTo(selBuf, ref selLen, "[");
                    AppendTo(selBuf, ref selLen, attr);
                    AppendTo(selBuf, ref selLen, "='");
                    AppendTo(selBuf, ref selLen, val);
                    AppendTo(selBuf, ref selLen, "']");
                    return;
                }
            }

            // Handle group-[] or peer-[]
            if (variant.StartsWith("group-["))
            {
                var content = variant.Slice(7, variant.Length - 8);
                AppendTo(prntBuf, ref prntLen, ".group");
                AppendTo(prntBuf, ref prntLen, content);
                return;
            }

            if (variant.StartsWith("peer-["))
            {
                var content = variant.Slice(6, variant.Length - 7);
                // Peer usually needs a sibling selector logic which is complex in sbox
                // but we follow standard web pattern and let the engine handle the '~' if needed
                AppendTo(prntBuf, ref prntLen, ".peer");
                AppendTo(prntBuf, ref prntLen, content);
                AppendTo(prntBuf, ref prntLen, " ~ ");
                return;
            }
        }

        private static void AppendTo(Span<char> buffer, ref int length, string text)
        {
            if (length + text.Length > buffer.Length) return;
            text.AsSpan().CopyTo(buffer.Slice(length));
            length += text.Length;
        }

        private static void AppendTo(Span<char> buffer, ref int length, ReadOnlySpan<char> text)
        {
            if (length + text.Length > buffer.Length) return;
            text.CopyTo(buffer.Slice(length));
            length += text.Length;
        }
    }
}
