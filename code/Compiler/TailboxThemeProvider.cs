namespace Tailbox.Compiler
{
    /// <summary>
    /// Optional base class for the developer's MAIN panel (root HUD, main menu, etc.)
    /// Extends TailboxPanel with a DefaultTheme property that is applied at startup.
    ///
    /// Usage — in ONE component only (your root/main panel):
    ///   @inherits TailboxThemeProvider
    ///
    ///   @code {
    ///       protected override string DefaultTheme => "dark";
    ///   }
    ///
    /// All other components keep @inherits TailboxPanel and automatically
    /// receive the theme via TailboxRuntime.OnThemeChanged.
    ///
    /// Equivalent to next-themes:
    ///   &lt;ThemeProvider defaultTheme="dark"&gt;
    /// </summary>
    public class TailboxThemeProvider : TailboxPanel
    {
        /// <summary>
        /// The default theme applied on startup: "light" or "dark".
        /// Override this in your component to change the default.
        /// </summary>
        protected virtual string DefaultTheme => "light";

        protected override void OnStart()
        {
            // Set BEFORE base.OnStart() so CurrentTheme reads the correct default.
            TailboxRuntime.DefaultTheme = DefaultTheme;
            base.OnStart();
        }
    }
}
