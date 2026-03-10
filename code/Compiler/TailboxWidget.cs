using System;
using Sandbox;
using Sandbox.UI;

namespace Tailbox.Compiler
{
    /// <summary>
    /// Base component class for s&box Razor panels utilizing Tailbox CSS.
    /// Handles reactive class translation and Just-In-Time (JIT) synchronization.
    /// </summary>
    /// <remarks>
    /// <para>
    /// <see cref="TailboxWidget"/> is designed to be inherited by any Razor component that uses Tailwind-style classes.
    /// It automatically intercepts the render lifecycle to translate raw classes into s&box-compatible tokens.
    /// </para>
    /// <list type="bullet">
    ///   <item><b>Automatic Translation:</b> Rewrites classes during <see cref="OnAfterTreeRender"/> to catch dynamic logic.</item>
    ///   <item><b>Reactive Sync:</b> Listens for global <see cref="TailboxRuntime.TranslationVersion"/> changes to trigger re-scans after compiler events.</item>
    ///   <item><b>JIT Commit:</b> Ensures newly encountered dynamic classes are immediately pushed to the native stylesheet.</item>
    /// </list>
    /// </remarks>
    public abstract class TailboxWidget : Panel
    {
        /// <summary>
        /// Local tracking of the compiler state to prevent redundant class rewrites.
        /// </summary>
        private int _lastTranslationVersion = -1;

        public TailboxWidget()
        {
            // Internal marker to help the parent TailboxPanel identify managed sub-trees.
            AddClass("tw-root");
        }

        /// <summary>
        /// Monitors global compiler updates to ensure runtime visual consistency.
        /// </summary>
        public override void Tick()
        {
            base.Tick();

            // Re-translate if the global translation state has evolved (e.g., JIT compile or scss hotload).
            if (_lastTranslationVersion != TailboxRuntime.TranslationVersion)
            {
                TailboxPanel.RewriteClasses(this, removeOrphans: true);
                _lastTranslationVersion = TailboxRuntime.TranslationVersion;

                // Force Razor template to re-render so GetClasses() picks up new code after hot reload.
                StateHasChanged();
            }
        }

        /// <summary>
        /// Core hook triggered after the Razor RenderTree rebuilds the panel's DOM elements.
        /// </summary>
        /// <param name="firstTime">True if this is the initial component creation.</param>
        protected override void OnAfterTreeRender(bool firstTime)
        {
            base.OnAfterTreeRender(firstTime);

            // Synchronize class names between Tailbox logic and s&box native styles.
            TailboxPanel.RewriteClasses(this, removeOrphans: !firstTime);

            // Request a dynamic JIT commit (respects debounce timer in TailboxRuntime).
            TailboxRuntime.RequestCommit();

            _lastTranslationVersion = TailboxRuntime.TranslationVersion;
        }
    }
}
