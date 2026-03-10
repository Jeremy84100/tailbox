using System;
using Sandbox;
using Sandbox.UI;

namespace Tailbox.Compiler
{
    /// <summary>
    /// Base class for all Razor components utilizing Tailbox CSS within s&box.
    /// 
    /// Usage:
    ///   @inherits TailboxPanel
    /// 
    /// This component automatically injects the compiled Tailbox stylesheet.
    /// There is no need to manually include <style> tags in your Razor files.
    /// 
    /// Dynamic and variant classes (e.g., hover:, w-[10px]) are automatically
    /// processed and renamed in the DOM post-render to ensure compatibility with 
    /// the s&box UI engine.
    /// </summary>
    public abstract class TailboxPanel : PanelComponent
    {
        private string _lastTheme;
        private string _lastColorTheme;
        internal static readonly System.Collections.Generic.HashSet<TailboxPanel> AllPanels = new();

        protected override void OnStart()
        {
            base.OnStart();
            AllPanels.Add(this);

            if (Panel != null)
                Panel.AddClass("tw-root");
            
            InjectStylesheet();
            ApplyTheme();
            _lastTheme = TailboxRuntime.CurrentTheme;
            _lastColorTheme = TailboxRuntime.ActiveColorTheme;
        }

        protected override void OnUpdate()
        {
            base.OnUpdate();
            
            // Check reference equality (survives Assembly Hotloads unlike static events)
            if (_currentTailboxSheet != TailboxRuntime.ParsedStyleSheet)
            {
                OnTailboxRecompiled();
            }

            if (_lastTheme != TailboxRuntime.CurrentTheme || _lastColorTheme != TailboxRuntime.ActiveColorTheme)
            {
                ApplyTheme();
                _lastTheme = TailboxRuntime.CurrentTheme;
                _lastColorTheme = TailboxRuntime.ActiveColorTheme;
            }
        }

        protected override void OnDestroy()
        {
            AllPanels.Remove(this);
            base.OnDestroy();
        }

        /// <summary>
        /// Forces global stylesheet update across all panels.
        /// Bypasses OnUpdate throttling when unfocused.
        /// </summary>
        internal static void ForceGlobalInject()
        {
            // We use a List snapshot or enumeration to avoid collection modified exceptions
            foreach (var panel in AllPanels)
            {
                if (panel.IsValid && panel._currentTailboxSheet != TailboxRuntime.ParsedStyleSheet)
                {
                    panel.OnTailboxRecompiled();
                }
            }
        }

        /// <summary>
        /// Applies the currently active theme by toggling the 'dark' class on the root Panel.
        /// </summary>
        protected virtual void ApplyTheme()
        {
            if (Panel == null) return;

            // Optional: reset old color themes. It's safer to clear previous theme class instead of replacing the whole string.
            // But doing a removeclass on all possible available color themes if they changed might be heavy.
            // s&box UI handles multiple identical classes correctly, but removing old classes is good.
            // A simpler way: just remove all string names from AvailableThemes + add the new one.
            foreach (var t in TailboxRuntime.AvailableColorThemes)
            {
                if (!string.IsNullOrEmpty(t)) Panel.RemoveClass(t);
            }

            var activeTheme = TailboxRuntime.ActiveColorTheme;
            if (!string.IsNullOrEmpty(activeTheme))
            {
                Panel.AddClass(activeTheme);
            }

            if (TailboxRuntime.CurrentTheme == "dark")
            {
                Panel.AddClass("dark");
                Panel.RemoveClass("light");
            }
            else
            {
                Panel.AddClass("light");
                Panel.RemoveClass("dark");
            }
        }

        private void OnTailboxRecompiled()
        {
            // Forces the stylesheet to update and the UI to re-render.
            InjectStylesheet();

            // Force a DOM re-scan to apply newly JIT-compiled CSS.
            if (Panel != null)
            {
                RewriteClasses(Panel, removeOrphans: true);

                // Force s&box to recalculate computed styles on all children.
                ForceStyleInvalidation(Panel);
            }

            ApplyTheme();
            _lastTheme = TailboxRuntime.CurrentTheme;

            StateHasChanged();
        }

        /// <summary>
        /// Recursively forces s&box to re-evaluate styles on all panels by toggling a dummy class.
        /// This is necessary because s&box caches computed styles and doesn't automatically 
        /// invalidate them when the stylesheet is replaced (e.g., after a color theme switch).
        /// </summary>
        /// <summary>
        /// Recursively forces s&box to re-evaluate styles on all panels by toggling a dummy class.
        /// This is necessary because s&box caches computed styles and doesn't automatically 
        /// invalidate them when the stylesheet is replaced (e.g., after a color theme switch).
        /// </summary>
        private static void ForceStyleInvalidation(Panel panel)
        {
            if (panel == null) return;

            // Toggle a unique property to force style invalidation without expensive class parsing
            panel.Style.PointerEvents = panel.Style.PointerEvents; 
            
            // If that fails to invalidate deeply, fallback to a small class toggle on root only
            // but for now, we rely on the native style property refresh.

            int count = panel.ChildrenCount;
            for (int i = 0; i < count; i++)
            {
                ForceStyleInvalidation(panel.GetChild(i));
            }
        }

        private Sandbox.UI.StyleSheet _currentTailboxSheet;

        /// <summary>
        /// Injects the globally compiled Tailbox stylesheet directly into this Panel's context.
        /// </summary>
        private void InjectStylesheet()
        {
            if (Panel == null) return;

            // Remove the previously injected stylesheet before adding a new one.
            if (_currentTailboxSheet != null)
            {
                Panel.StyleSheet.Remove(_currentTailboxSheet);
                _currentTailboxSheet = null;
            }

            // StyleSheet parsing is centralized in TailboxRuntime.
            var newSheet = TailboxRuntime.ParsedStyleSheet;
            if (newSheet != null)
            {
                Panel.StyleSheet.Add(newSheet);
                _currentTailboxSheet = newSheet;
            }
        }

        protected override void OnTreeFirstBuilt()
        {
            base.OnTreeFirstBuilt();
            if (Panel != null)
            {
                var prevSheet = TailboxRuntime.ParsedStyleSheet;
                RewriteClasses(Panel, removeOrphans: false);
                
                if (TailboxRuntime._isJITDirty)
                {
                    TailboxRuntime.RequestCommit();
                }

                if (prevSheet != TailboxRuntime.ParsedStyleSheet)
                {
                    InjectStylesheet();
                }
            }
        }

        /// <summary>
        /// Hooked after every subsequent Razor render (e.g., after StateHasChanged).
        /// Since the DOM has been modified, we translate newly added classes and 
        /// rigorously clean up any orphaned s&box classes whose source raw classes have been removed.
        /// </summary>
        protected override void OnTreeBuilt()
        {
            base.OnTreeBuilt();
            if (Panel != null)
            {
                var prevSheet = TailboxRuntime.ParsedStyleSheet;
                RewriteClasses(Panel, removeOrphans: true);

                // Same: if classes were discovered by a state change (e.g., conditional Razor "if")
                if (TailboxRuntime._isJITDirty)
                {
                    TailboxRuntime.RequestCommit();
                }

                if (prevSheet != TailboxRuntime.ParsedStyleSheet)
                {
                    InjectStylesheet();
                }
            }
        }

        /// <summary>
        /// Recursively traverses the panel tree to manage class translations.
        /// Replaces raw Tailbox classes containing invalid characters with their sanitized 
        /// s&box equivalents.
        /// </summary>
        public static void RewriteClasses(Panel panel, bool removeOrphans)
        {
            if (panel == null) return;

            string classesStr = panel.Classes;
            if (string.IsNullOrEmpty(classesStr)) goto ParseChildren;
            
            ReadOnlySpan<char> span = classesStr.AsSpan();

            while (!span.IsEmpty)
            {
                int startIdx = 0;
                while (startIdx < span.Length && char.IsWhiteSpace(span[startIdx]))
                {
                    startIdx++;
                }
                
                if (startIdx >= span.Length) break;
                span = span.Slice(startIdx);

                int spaceIdx = span.IndexOf(' ');
                ReadOnlySpan<char> clsSpan;

                if (spaceIdx == -1)
                {
                    clsSpan = span;
                    span = default;
                }
                else
                {
                    clsSpan = span.Slice(0, spaceIdx);
                    span = span.Slice(spaceIdx + 1);
                }

                if (clsSpan.IsEmpty) continue;

                // Optimization: If the substring doesn't contain characters that need sanitizing 
                // and it's not starting with a special char, we can avoid the dictionary lookup or string allocation
                // if it's already a known sbox valid class. But since TryJITCompile might be needed,
                // we'll just check if it contains special chars that require dictionary lookup.
                // In C# 11+, we could use AlternateLookup for Span, but for compatibility, we allocate here.
                string cls = clsSpan.ToString();

                if (TailboxRuntime.RenamedClasses.TryGetValue(cls, out string sanitizedClass) || TailboxRuntime.TryJITCompile(cls, out sanitizedClass))
                {
                    if (!panel.HasClass(sanitizedClass))
                    {
                        panel.AddClass(sanitizedClass);
                    }
                }
            }

            // Reverse orphan cleanup: remove sanitized classes whose raw origin is no longer in DOM.
            // This handles conditional Razor toggling (e.g., selected vs unselected state) where
            // old sanitized classes like 'hover--bg-blue-500_30' persist after Razor swaps them out.
            // Reverse orphan cleanup: remove sanitized classes whose raw origin is no longer in DOM.
            // Optimized: We only check the classes currently present on the panel, rather than 
            // iterating through the entire global dictionary.
            if (removeOrphans && !string.IsNullOrEmpty(classesStr))
            {
                foreach (var panelClass in classesStr.Split(' ', StringSplitOptions.RemoveEmptyEntries))
                {
                    // If this class is a sanitized one, check if its raw origin is still there
                    if (TailboxRuntime.InverseRenamedClasses.TryGetValue(panelClass, out string rawOrigin))
                    {
                        if (!panel.HasClass(rawOrigin))
                        {
                            panel.RemoveClass(panelClass);
                        }
                    }
                }
            }

        ParseChildren:

            var childrenCount = panel.ChildrenCount;
            for (int i = 0; i < childrenCount; i++)
            {
                var child = panel.GetChild(i);
                if (child == null) continue;

                // Skip children that are themselves TailboxPanels, as they manage their own lifecycle.
                if (child.HasClass("tw-root")) continue;

                RewriteClasses(child, removeOrphans);
            }
        }

    }
}
