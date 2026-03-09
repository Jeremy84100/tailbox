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
        /// <summary>
        /// The base utility class without any variants (e.g., "bg-red-500" from "md:hover:bg-red-500").
        /// </summary>
        public readonly string BaseUtility;
        
        /// <summary>
        /// Suffixes to be appended to the CSS selector (e.g., ":hover", ".disabled").
        /// </summary>
        public readonly string SelectorModifier;
        
        /// <summary>
        /// Selectors to be prepended to the final rule (e.g., ".dark ", ".group:hover ").
        /// </summary>
        public readonly string ParentSelector;
        
        /// <summary>
        /// The optional Media Query wrapper (e.g., "@media (min-width: 768px)"). 
        /// Currently null as s&box native CSS handling is primarily class-based.
        /// </summary>
        public readonly string MediaQuery;

        public VariantResult(string baseUtility, string selectorModifier = "", string parentSelector = "", string mediaQuery = null)
        {
            BaseUtility = baseUtility;
            SelectorModifier = selectorModifier;
            ParentSelector = parentSelector;
            MediaQuery = mediaQuery;
        }

        public bool Equals(VariantResult other)
        {
            return BaseUtility == other.BaseUtility &&
                   SelectorModifier == other.SelectorModifier &&
                   ParentSelector == other.ParentSelector &&
                   MediaQuery == other.MediaQuery;
        }

        public override bool Equals(object obj) => obj is VariantResult other && Equals(other);
        
        public override int GetHashCode() => HashCode.Combine(BaseUtility, SelectorModifier, ParentSelector, MediaQuery);
        
        public static bool operator ==(VariantResult left, VariantResult right) => left.Equals(right);
        public static bool operator !=(VariantResult left, VariantResult right) => !left.Equals(right);
    }

    /// <summary>
    /// The core engineering engine for parsing Tailbox CSS variants.
    /// Translates modern web state modifiers (hover, group-focus, dark) into s&box-compatible CSS.
    /// </summary>
    /// <remarks>
    /// <para>
    /// This manager implements a high-performance, zero-allocation parsing pipeline optimized for 
    /// s&box's real-time hot-reloading needs:
    /// </para>
    /// <list type="bullet">
    ///   <item><b>Zero Allocation:</b> Uses <see cref="ReadOnlySpan{T}"/> and <see langword="stackalloc"/> buffers for all intermediate parsing.</item>
    ///   <item><b>Bitwise Logic:</b> Gathers variants as bit-flags to avoid redundant string building.</item>
    ///   <item><b>Thread-Local Cache:</b> Uses <see cref="ThreadStaticAttribute"/> to eliminate lock contention on the main thread.</item>
    ///   <item><b>Collision-Safe Hashing:</b> Uses hash-check followed by SequenceEqual on spans to ensure cache integrity.</item>
    /// </list>
    /// </remarks>
    public static class VariantManager
    {
        // ─── Storage & Caching ──────────────────────────────────────────────────

        [ThreadStatic]
        private static Dictionary<int, CacheEntry> _cache;

        private static Dictionary<int, CacheEntry> Cache
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => _cache ??= new Dictionary<int, CacheEntry>(256);
        }

        private struct CacheEntry
        {
            public string OriginalToken;
            public VariantResult Result;
        }

        // ─── Flag Definitions ───────────────────────────────────────────────────

        [Flags]
        private enum VariantType : uint
        {
            None = 0,
            
            // Native Pseudo-Classes
            Hover = 1 << 0,
            Focus = 1 << 1,
            Active = 1 << 2,
            First = 1 << 3,
            Last = 1 << 4,
            OnlyChild = 1 << 5,
            Empty = 1 << 6,
            Even = 1 << 7,
            Odd = 1 << 8,
            Before = 1 << 9,
            After = 1 << 10,
            
            // Class-Based States
            Disabled = 1 << 11,
            Placeholder = 1 << 12,
            FocusWithin = 1 << 13,
            FocusVisible = 1 << 14,
            Checked = 1 << 15,
            Open = 1 << 16,
            Invalid = 1 << 17,
            Required = 1 << 18,
            
            // Context Selectors
            Dark = 1 << 19,
            Light = 1 << 20,
            GroupHover = 1 << 21,
            GroupFocus = 1 << 22,
            GroupActive = 1 << 23,
            PeerHover = 1 << 24,
            PeerFocus = 1 << 25,
            PeerActive = 1 << 26
        }

        private const VariantType SelectorMask =
            VariantType.Hover | VariantType.Focus | VariantType.Active |
            VariantType.First | VariantType.Last | VariantType.OnlyChild |
            VariantType.Empty | VariantType.Even | VariantType.Odd |
            VariantType.Before | VariantType.After |
            VariantType.Disabled | VariantType.Placeholder |
            VariantType.FocusWithin | VariantType.FocusVisible |
            VariantType.Checked | VariantType.Open |
            VariantType.Invalid | VariantType.Required;

        private const VariantType ParentMask =
            VariantType.Dark | VariantType.Light |
            VariantType.GroupHover | VariantType.GroupFocus | VariantType.GroupActive |
            VariantType.PeerHover | VariantType.PeerFocus | VariantType.PeerActive;

        // ─── Public API ─────────────────────────────────────────────────────────

        /// <summary>
        /// Parses a CSS token (e.g., "dark:hover:bg-primary") into a <see cref="VariantResult"/>.
        /// </summary>
        /// <param name="classToken">The raw class token from Razor content.</param>
        /// <returns>A result containing base name and CSS modifiers.</returns>
        public static VariantResult ParseVariants(ReadOnlySpan<char> classToken)
        {
            if (classToken.IsEmpty)
                return new VariantResult(string.Empty);

            // Fast path for classes without variants
            int lastColonIndex = classToken.LastIndexOf(':');
            if (lastColonIndex == -1) 
            {
                return new VariantResult(classToken.ToString());
            }

            // Cache lookup: hashing the span content
            var cache = Cache;
            int hash = string.GetHashCode(classToken);
            
            if (cache.TryGetValue(hash, out var entry) && classToken.SequenceEqual(entry.OriginalToken.AsSpan()))
            {
                return entry.Result;
            }

            // Miss: Perform deep parse and store
            var result = ParseVariantsCore(classToken, lastColonIndex);
            cache[hash] = new CacheEntry { OriginalToken = classToken.ToString(), Result = result };
            return result;
        }

        // ─── Internals ──────────────────────────────────────────────────────────

        /// <summary>
        /// Orchestrates the split of variants and base utility.
        /// </summary>
        private static VariantResult ParseVariantsCore(ReadOnlySpan<char> classToken, int lastColonIndex)
        {
            string baseUtility = classToken.Slice(lastColonIndex + 1).ToString();
            
            // Stack-allocated buffers to prevent heap thrashing
            Span<char> selectorBuffer = stackalloc char[128];
            int selectorLen = 0;
            
            Span<char> parentBuffer = stackalloc char[128];
            int parentLen = 0;

            var variantsSpan = classToken.Slice(0, lastColonIndex);
            VariantType flags = VariantType.None;
            
            while (variantsSpan.Length > 0)
            {
                int colonIndex = variantsSpan.IndexOf(':');
                ReadOnlySpan<char> variant;
                
                if (colonIndex == -1)
                {
                    variant = variantsSpan;
                    variantsSpan = ReadOnlySpan<char>.Empty;
                }
                else
                {
                    variant = variantsSpan.Slice(0, colonIndex);
                    variantsSpan = variantsSpan.Slice(colonIndex + 1);
                }

                // High-performance flag lookup
                var flag = GetVariantFlag(variant);
                if (flag != VariantType.None)
                {
                    flags |= flag;
                    continue;
                }

                // Complex attribute variants (data-, aria-, etc.)
                ParseComplexVariant(variant, selectorBuffer, ref selectorLen, parentBuffer, ref parentLen);
            }

            // Build final modifier strings from gathered bits
            string selectorModifier = string.Empty;
            string parentSelector = string.Empty;

            if (flags != VariantType.None || parentLen > 0 || selectorLen > 0)
            {
                // Process Parent Selectors
                if ((flags & ParentMask) != 0)
                {
                    if ((flags & VariantType.Dark) != 0) AppendTo(parentBuffer, ref parentLen, ".dark ");
                    if ((flags & VariantType.Light) != 0) AppendTo(parentBuffer, ref parentLen, ".light ");
                    if ((flags & VariantType.GroupHover) != 0) AppendTo(parentBuffer, ref parentLen, ".group:hover ");
                    if ((flags & VariantType.GroupFocus) != 0) AppendTo(parentBuffer, ref parentLen, ".group:focus ");
                    if ((flags & VariantType.GroupActive) != 0) AppendTo(parentBuffer, ref parentLen, ".group:active ");
                    if ((flags & VariantType.PeerHover) != 0) AppendTo(parentBuffer, ref parentLen, ".peer:hover ~ ");
                    if ((flags & VariantType.PeerFocus) != 0) AppendTo(parentBuffer, ref parentLen, ".peer:focus ~ ");
                    if ((flags & VariantType.PeerActive) != 0) AppendTo(parentBuffer, ref parentLen, ".peer:active ~ ");
                }

                if (parentLen > 0)
                    parentSelector = parentBuffer.Slice(0, parentLen).ToString();

                // Process Selector Modifiers
                if ((flags & SelectorMask) != 0)
                {
                    if ((flags & VariantType.Hover) != 0) AppendTo(selectorBuffer, ref selectorLen, ":hover");
                    if ((flags & VariantType.Focus) != 0) AppendTo(selectorBuffer, ref selectorLen, ":focus");
                    if ((flags & VariantType.Active) != 0) AppendTo(selectorBuffer, ref selectorLen, ":active");
                    if ((flags & VariantType.First) != 0) AppendTo(selectorBuffer, ref selectorLen, ":first-child");
                    if ((flags & VariantType.Last) != 0) AppendTo(selectorBuffer, ref selectorLen, ":last-child");
                    if ((flags & VariantType.OnlyChild) != 0) AppendTo(selectorBuffer, ref selectorLen, ":only-child");
                    if ((flags & VariantType.Empty) != 0) AppendTo(selectorBuffer, ref selectorLen, ":empty");
                    if ((flags & VariantType.Even) != 0) AppendTo(selectorBuffer, ref selectorLen, ":nth-child(even)");
                    if ((flags & VariantType.Odd) != 0) AppendTo(selectorBuffer, ref selectorLen, ":nth-child(odd)");
                    if ((flags & VariantType.Before) != 0) AppendTo(selectorBuffer, ref selectorLen, "::before");
                    if ((flags & VariantType.After) != 0) AppendTo(selectorBuffer, ref selectorLen, "::after");
                    
                    if ((flags & VariantType.Disabled) != 0) AppendTo(selectorBuffer, ref selectorLen, ".disabled");
                    if ((flags & VariantType.Placeholder) != 0) AppendTo(selectorBuffer, ref selectorLen, ".placeholder");
                    if ((flags & VariantType.FocusWithin) != 0) AppendTo(selectorBuffer, ref selectorLen, ".focus-within");
                    if ((flags & VariantType.FocusVisible) != 0) AppendTo(selectorBuffer, ref selectorLen, ".focus-visible");
                    if ((flags & VariantType.Checked) != 0) AppendTo(selectorBuffer, ref selectorLen, ".checked");
                    if ((flags & VariantType.Open) != 0) AppendTo(selectorBuffer, ref selectorLen, ".open");
                    if ((flags & VariantType.Invalid) != 0) AppendTo(selectorBuffer, ref selectorLen, ".invalid");
                    if ((flags & VariantType.Required) != 0) AppendTo(selectorBuffer, ref selectorLen, ".required");
                }

                if (selectorLen > 0)
                    selectorModifier = selectorBuffer.Slice(0, selectorLen).ToString();
            }

            return new VariantResult(baseUtility, selectorModifier, parentSelector, null);
        }

        /// <summary>
        /// Handles complex variants like data-*, aria-*, and group-data-*.
        /// </summary>
        private static void ParseComplexVariant(ReadOnlySpan<char> variant, Span<char> selBuf, ref int selLen, Span<char> prntBuf, ref int prntLen)
        {
            if (variant.Length <= 5) return;

            if (variant.StartsWith("data-"))
            {
                AppendAttribute(selBuf, ref selLen, "data-", variant.Slice(5));
            }
            else if (variant.StartsWith("in-data-"))
            {
                AppendAttribute(prntBuf, ref prntLen, "data-", variant.Slice(8));
                AppendTo(prntBuf, ref prntLen, " ");
            }
            else if (variant.StartsWith("group-data-"))
            {
                AppendTo(prntBuf, ref prntLen, ".group");
                AppendAttribute(prntBuf, ref prntLen, "data-", variant.Slice(11));
                AppendTo(prntBuf, ref prntLen, " ");
            }
            else if (variant.StartsWith("peer-data-"))
            {
                AppendTo(prntBuf, ref prntLen, ".peer");
                AppendAttribute(prntBuf, ref prntLen, "data-", variant.Slice(10));
                AppendTo(prntBuf, ref prntLen, " ~ ");
            }
            else if (variant.StartsWith("aria-"))
            {
                AppendAttribute(selBuf, ref selLen, "aria-", variant.Slice(5));
            }
            else if (variant.StartsWith("in-aria-"))
            {
                AppendAttribute(prntBuf, ref prntLen, "aria-", variant.Slice(8));
                AppendTo(prntBuf, ref prntLen, " ");
            }
            else if (variant.StartsWith("group-aria-"))
            {
                AppendTo(prntBuf, ref prntLen, ".group");
                AppendAttribute(prntBuf, ref prntLen, "aria-", variant.Slice(11));
                AppendTo(prntBuf, ref prntLen, " ");
            }
        }

        /// <summary>
        /// Appends a string directly into the target Span buffer. Bounds-guarded.
        /// </summary>
        private static void AppendTo(Span<char> buffer, ref int length, string text)
        {
            if (length + text.Length > buffer.Length) return;
            text.AsSpan().CopyTo(buffer.Slice(length));
            length += text.Length;
        }

        /// <summary>
        /// Translates Tailwind-style attribute variants into s&box-compatible class selectors.
        /// </summary>
        /// <remarks>
        /// Example: [state=checked] -> .data-state--checked
        /// </remarks>
        private static void AppendAttribute(Span<char> buffer, ref int length, string prefix, ReadOnlySpan<char> suffix)
        {
            // Strip group name suffix if present
            int slashIdx = suffix.IndexOf('/');
            if (slashIdx != -1) suffix = suffix.Slice(0, slashIdx);

            if (length + 1 + prefix.Length > buffer.Length) return;

            // Handle [key=value] or [key]
            if (suffix.Length > 2 && suffix[0] == '[' && suffix[suffix.Length - 1] == ']')
            {
                var inner = suffix.Slice(1, suffix.Length - 2);
                int eqIdx = inner.IndexOf('=');
                
                buffer[length++] = '[';
                prefix.AsSpan().CopyTo(buffer.Slice(length));
                length += prefix.Length;
                
                if (eqIdx != -1)
                {
                    var key = inner.Slice(0, eqIdx);
                    var val = inner.Slice(eqIdx + 1);
                    
                    // Add space for quotes: key.Length + 1(=) + 1(") + val.Length + 1(") + 1(]) 
                    if (length + key.Length + 1 + 1 + val.Length + 1 + 1 > buffer.Length) return;
                    
                    key.CopyTo(buffer.Slice(length));
                    length += key.Length;
                    buffer[length++] = '=';
                    buffer[length++] = '"';
                    val.CopyTo(buffer.Slice(length));
                    length += val.Length;
                    buffer[length++] = '"';
                    buffer[length++] = ']';
                    return;
                }
                
                if (length + inner.Length + 1 > buffer.Length) return;
                inner.CopyTo(buffer.Slice(length));
                length += inner.Length;
                buffer[length++] = ']';
                return;
            }
            
            // Standard approach without brackets
            buffer[length++] = '.';
            prefix.AsSpan().CopyTo(buffer.Slice(length));
            length += prefix.Length;
            
            if (length + suffix.Length > buffer.Length) return;
            suffix.CopyTo(buffer.Slice(length));
            length += suffix.Length;
        }

        /// <summary>
        /// Mapping of string variant names to bitwise flags. 
        /// Optimized by C# compiler into a jump table.
        /// </summary>
        private static VariantType GetVariantFlag(ReadOnlySpan<char> variant)
        {
            return variant switch
            {
                "hover" => VariantType.Hover,
                "focus" => VariantType.Focus,
                "active" => VariantType.Active,
                "disabled" => VariantType.Disabled,
                "dark" => VariantType.Dark,
                "group-hover" => VariantType.GroupHover,
                "group-focus" => VariantType.GroupFocus,
                "group-active" => VariantType.GroupActive,
                "before" => VariantType.Before,
                "after" => VariantType.After,
                "first" => VariantType.First,
                "last" => VariantType.Last,
                "only" => VariantType.OnlyChild,
                "empty" => VariantType.Empty,
                "placeholder" => VariantType.Placeholder,
                "checked" => VariantType.Checked,
                "open" => VariantType.Open,
                "invalid" => VariantType.Invalid,
                "required" => VariantType.Required,
                "peer-hover" => VariantType.PeerHover,
                "peer-focus" => VariantType.PeerFocus,
                "peer-active" => VariantType.PeerActive,
                "even" => VariantType.Even,
                "odd" => VariantType.Odd,
                "focus-within" => VariantType.FocusWithin,
                "focus-visible" => VariantType.FocusVisible,
                "light" => VariantType.Light,
                _ => VariantType.None
            };
        }
    }
}
