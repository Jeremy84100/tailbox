using System;
using System.Collections.Generic;

namespace Tailbox.Compiler
{
    public readonly struct FontSizeValue
    {
        public string Size { get; }
        public string LineHeight { get; }
        public string LetterSpacing { get; }
        public string FontWeight { get; }

        public FontSizeValue(string size, string lineHeight = null, string letterSpacing = null, string fontWeight = null)
        {
            Size = size;
            LineHeight = lineHeight;
            LetterSpacing = letterSpacing;
            FontWeight = fontWeight;
        }
    }

    public static class DefaultTheme
    {
        // === Colors ===

        public static readonly Dictionary<string, string> Colors = DefaultColors.All;

        public static readonly Dictionary<string, string> Spacing = new(StringComparer.Ordinal)
        {
            { "px", "1px" },
            { "0", "0px" },
            { "0.5", "0.125rem" },
            { "1", "0.25rem" },
            { "1.5", "0.375rem" },
            { "2", "0.5rem" },
            { "2.5", "0.625rem" },
            { "3", "0.75rem" },
            { "3.5", "0.875rem" },
            { "4", "1rem" },
            { "5", "1.25rem" },
            { "6", "1.5rem" },
            { "7", "1.75rem" },
            { "8", "2rem" },
            { "9", "2.25rem" },
            { "10", "2.5rem" },
            { "11", "2.75rem" },
            { "12", "3rem" },
            { "14", "3.5rem" },
            { "16", "4rem" },
            { "20", "5rem" },
            { "24", "6rem" },
            { "28", "7rem" },
            { "32", "8rem" },
            { "36", "9rem" },
            { "40", "10rem" },
            { "44", "11rem" },
            { "48", "12rem" },
            { "52", "13rem" },
            { "56", "14rem" },
            { "60", "15rem" },
            { "64", "16rem" },
            { "72", "18rem" },
            { "80", "20rem" },
            { "96", "24rem" }
        };

        public static readonly Dictionary<string, string> Opacity = new(StringComparer.Ordinal)
        {
            { "0", "0" },
            { "5", "0.05" },
            { "10", "0.1" },
            { "15", "0.15" },
            { "20", "0.2" },
            { "25", "0.25" },
            { "30", "0.3" },
            { "35", "0.35" },
            { "40", "0.4" },
            { "45", "0.45" },
            { "50", "0.5" },
            { "55", "0.55" },
            { "60", "0.6" },
            { "65", "0.65" },
            { "70", "0.7" },
            { "75", "0.75" },
            { "80", "0.8" },
            { "85", "0.85" },
            { "90", "0.9" },
            { "95", "0.95" },
            { "100", "1" }
        };

        // === Animation ===

        // s&box: animation-timing-function supports linear | ease | ease-in | ease-out | ease-in-out (no cubic-bezier)
        // animation: name duration timing-function iteration-count
        public static readonly Dictionary<string, string> Animation = new(StringComparer.Ordinal)
        {
            { "none",   "none" },
            { "spin",   "spin 1 linear infinite" },
            { "ping",   "ping 1 ease-out infinite" },
            { "pulse",  "pulse 2 ease-in-out infinite" },
            { "bounce", "bounce 1 ease-in-out infinite" }
        };

        // === Aspect Ratio ===

        public static readonly Dictionary<string, string> AspectRatio = new(StringComparer.Ordinal)
        {
            { "auto", "auto" },
            { "square", "1 / 1" },
            { "video", "16 / 9" }
        };

        // === Borders ===

        public static readonly Dictionary<string, string> BorderRadius = new(StringComparer.Ordinal)
        {
            { "none", "0px" },
            { "sm", "0.125rem" },
            { "DEFAULT", "0.25rem" },
            { "md", "0.375rem" },
            { "lg", "0.5rem" },
            { "xl", "0.75rem" },
            { "2xl", "1rem" },
            { "3xl", "1.5rem" },
            { "full", "9999px" }
        };

        public static readonly Dictionary<string, string> BorderWidth = new(StringComparer.Ordinal)
        {
            { "DEFAULT", "1px" },
            { "0", "0px" },
            { "2", "2px" },
            { "4", "4px" },
            { "8", "8px" }
        };

        public static readonly Dictionary<string, string> BorderColor = new(Colors, StringComparer.Ordinal)
        {
            { "DEFAULT", Colors["gray-200"] }
        };

        // === Filters ===

        public static readonly Dictionary<string, string> Blur = new(StringComparer.Ordinal)
        {
            { "0",       "0px" },   // blur-0
            { "none",    "0px" },   // blur-none (alias)
            { "xs",      "2px" },
            { "sm",      "4px" },
            { "DEFAULT", "8px" },
            { "md",      "12px" },
            { "lg",      "16px" },
            { "xl",      "24px" },
            { "2xl",     "40px" },
            { "3xl",     "64px" }
        };

        public static readonly Dictionary<string, string> Brightness = new(StringComparer.Ordinal)
        {
            { "0", "0" }, { "50", ".5" }, { "75", ".75" }, { "90", ".9" },
            { "95", ".95" }, { "100", "1" }, { "105", "1.05" }, { "110", "1.1" },
            { "125", "1.25" }, { "150", "1.5" }, { "200", "2" }
        };

        public static readonly Dictionary<string, string> Contrast = new(StringComparer.Ordinal)
        {
            { "0", "0" }, { "50", ".5" }, { "75", ".75" }, { "100", "1" },
            { "125", "1.25" }, { "150", "1.5" }, { "200", "2" }
        };

        public static readonly Dictionary<string, string> Grayscale = new(StringComparer.Ordinal)
        {
            { "0", "0" },
            { "DEFAULT", "100%" }
        };

        public static readonly Dictionary<string, string> HueRotate = new(StringComparer.Ordinal)
        {
            { "0", "0deg" }, { "15", "15deg" }, { "30", "30deg" },
            { "60", "60deg" }, { "90", "90deg" }, { "180", "180deg" }
        };

        public static readonly Dictionary<string, string> Invert = new(StringComparer.Ordinal)
        {
            { "0", "0" },
            { "DEFAULT", "100%" }
        };

        public static readonly Dictionary<string, string> Saturate = new(StringComparer.Ordinal)
        {
            { "0", "0" }, { "50", ".5" }, { "100", "1" }, { "150", "1.5" }, { "200", "2" }
        };

        public static readonly Dictionary<string, string> Sepia = new(StringComparer.Ordinal)
        {
            { "0", "0" },
            { "DEFAULT", "100%" }
        };

        // === Shadows ===

        // s&box box-shadow format: Length Length Length(blur) Length(spread) Color
        // Using rgba() format — s&box does not support modern rgb(X X X / A) syntax
        // Multi-shadow (comma-separated) limited to single shadow for safety
        public static readonly Dictionary<string, string> BoxShadow = new(StringComparer.Ordinal)
        {
            { "sm",      "0 1px 2px 0 rgba(0,0,0,0.05)" },
            { "DEFAULT", "0 1px 3px 0 rgba(0,0,0,0.1)" },
            { "md",      "0 4px 6px -1px rgba(0,0,0,0.1)" },
            { "lg",      "0 10px 15px -3px rgba(0,0,0,0.1)" },
            { "xl",      "0 20px 25px -5px rgba(0,0,0,0.1)" },
            { "2xl",     "0 25px 50px -12px rgba(0,0,0,0.25)" },
            { "inner",   "inset 0 2px 4px 0 rgba(0,0,0,0.05)" },
            { "none",    "none" }
        };

        // BackgroundSize removed — cover/contain not supported by s&box Length type
        public static readonly Dictionary<string, string> BackgroundSize = new(StringComparer.Ordinal)
        {
            { "auto", "auto" }
        };

        // s&box: background-position: Length, Length (optional)
        public static readonly Dictionary<string, string> BackgroundPosition = new(StringComparer.Ordinal)
        {
            { "bottom",        "bottom" },
            { "center",        "center" },
            { "left",          "left" },
            { "left-bottom",   "left bottom" },
            { "left-top",      "left top" },
            { "right",         "right" },
            { "right-bottom",  "right bottom" },
            { "right-top",     "right top" },
            { "top",           "top" }
        };

        public static readonly Dictionary<string, string> Content = new(StringComparer.Ordinal)
        {
            { "none", "none" }
        };

        // === Cursor ===
        // s&box supports: none | pointer | progress | wait | crosshair | text | move | not-allowed | (custom strings)
        // All other web cursors (grab, resize, zoom, alias, copy...) are NOT supported

        public static readonly Dictionary<string, string> Cursor = new(StringComparer.Ordinal)
        {
            { "none",        "none" },
            { "pointer",     "pointer" },
            { "progress",    "progress" },
            { "wait",        "wait" },
            { "crosshair",   "crosshair" },
            { "text",        "text" },
            { "move",        "move" },
            { "not-allowed", "not-allowed" }
        };

        public static readonly Dictionary<string, string> FlexBasis = new(Spacing, StringComparer.Ordinal)
        {
            { "auto", "auto" },
            { "1/2", "50%" },
            { "1/3", "33.333333%" },
            { "2/3", "66.666667%" },
            { "1/4", "25%" },
            { "2/4", "50%" },
            { "3/4", "75%" },
            { "1/5", "20%" },
            { "2/5", "40%" },
            { "3/5", "60%" },
            { "4/5", "80%" },
            { "1/6", "16.666667%" },
            { "2/6", "33.333333%" },
            { "3/6", "50%" },
            { "4/6", "66.666667%" },
            { "5/6", "83.333333%" },
            { "1/12", "8.333333%" },
            { "2/12", "16.666667%" },
            { "3/12", "25%" },
            { "4/12", "33.333333%" },
            { "5/12", "41.666667%" },
            { "6/12", "50%" },
            { "7/12", "58.333333%" },
            { "8/12", "66.666667%" },
            { "9/12", "75%" },
            { "10/12", "83.333333%" },
            { "11/12", "91.666667%" },
            { "full", "100%" }
        };

        public static readonly Dictionary<string, string> FlexGrow = new(StringComparer.Ordinal)
        {
            { "0", "0" },
            { "DEFAULT", "1" }
        };

        public static readonly Dictionary<string, string> FlexShrink = new(StringComparer.Ordinal)
        {
            { "0", "0" },
            { "DEFAULT", "1" }
        };

        // === Typography ===
        // s&box supports only a single font name (no fallback list)
        // FontFamilyPlugin takes the first name from each entry

        public static readonly Dictionary<string, string> FontFamily = new(StringComparer.Ordinal)
        {
            { "sans",  "Arial" },    // ui-sans-serif is a CSS alias, not a real font name in s&box
            { "serif", "Georgia" },
            { "mono",  "Consolas" }
        };

        public static readonly Dictionary<string, FontSizeValue> FontSize = new(StringComparer.Ordinal)
        {
            { "xs", new FontSizeValue("0.75rem", "1rem") },
            { "sm", new FontSizeValue("0.875rem", "1.25rem") },
            { "base", new FontSizeValue("1rem", "1.5rem") },
            { "lg", new FontSizeValue("1.125rem", "1.75rem") },
            { "xl", new FontSizeValue("1.25rem", "1.75rem") },
            { "2xl", new FontSizeValue("1.5rem", "2rem") },
            { "3xl", new FontSizeValue("1.875rem", "2.25rem") },
            { "4xl", new FontSizeValue("2.25rem", "2.5rem") },
            { "5xl", new FontSizeValue("3rem", "1") },
            { "6xl", new FontSizeValue("3.75rem", "1") },
            { "7xl", new FontSizeValue("4.5rem", "1") },
            { "8xl", new FontSizeValue("6rem", "1") },
            { "9xl", new FontSizeValue("8rem", "1") }
        };

        public static readonly Dictionary<string, string> FontWeight = new(StringComparer.Ordinal)
        {
            { "thin", "100" },
            { "extralight", "200" },
            { "light", "300" },
            { "normal", "400" },
            { "medium", "500" },
            { "semibold", "600" },
            { "bold", "700" },
            { "extrabold", "800" },
            { "black", "900" }
        };

        public static readonly Dictionary<string, string> LineHeight = new(StringComparer.Ordinal)
        {
            { "none", "1" },
            { "tight", "1.25" },
            { "snug", "1.375" },
            { "normal", "1.5" },
            { "relaxed", "1.625" },
            { "loose", "2" },
            { "3", ".75rem" },
            { "4", "1rem" },
            { "5", "1.25rem" },
            { "6", "1.5rem" },
            { "7", "1.75rem" },
            { "8", "2rem" },
            { "9", "2.25rem" },
            { "10", "2.5rem" }
        };

        public static readonly Dictionary<string, string> LetterSpacing = new(StringComparer.Ordinal)
        {
            { "tighter", "-0.05em" },
            { "tight", "-0.025em" },
            { "normal", "0em" },
            { "wide", "0.025em" },
            { "wider", "0.05em" },
            { "widest", "0.1em" }
        };

        // === Spacing ===

        public static readonly Dictionary<string, string> Gap = Spacing;
        public static readonly Dictionary<string, string> Space = Spacing;
        public static readonly Dictionary<string, string> Padding = Spacing;
        public static readonly Dictionary<string, string> Margin = new(Spacing, StringComparer.Ordinal)
        {
            { "auto", "auto" }
        };
        // === Transitions ===
        // s&box uses Float (seconds) for transition-delay and transition-duration

        public static readonly Dictionary<string, string> TransitionDelay = new(StringComparer.Ordinal)
        {
            { "0",    "0" },
            { "75",   "0.075" },
            { "100",  "0.1" },
            { "150",  "0.15" },
            { "200",  "0.2" },
            { "300",  "0.3" },
            { "500",  "0.5" },
            { "700",  "0.7" },
            { "1000", "1" }
        };

        public static readonly Dictionary<string, string> TransitionDuration = new(StringComparer.Ordinal)
        {
            { "DEFAULT", "0.15" },  // 150ms default
            { "0",       "0" },
            { "75",      "0.075" },
            { "100",     "0.1" },
            { "150",     "0.15" },
            { "200",     "0.2" },
            { "300",     "0.3" },
            { "500",     "0.5" },
            { "700",     "0.7" },
            { "1000",    "1" }
        };

        // s&box: transition-timing-function supports linear | ease | ease-in | ease-out | ease-in-out
        // cubic-bezier() is NOT supported — values mapped to nearest equivalent
        public static readonly Dictionary<string, string> TransitionTimingFunction = new(StringComparer.Ordinal)
        {
            { "DEFAULT", "ease" },       // cubic-bezier(0.4,0,0.2,1) → ease
            { "linear",  "linear" },
            { "in",      "ease-in" },    // cubic-bezier(0.4,0,1,1)
            { "out",     "ease-out" },   // cubic-bezier(0,0,0.2,1)
            { "in-out",  "ease-in-out" } // cubic-bezier(0.4,0,0.2,1)
        };

        // s&box: transition-property: String
        public static readonly Dictionary<string, string> TransitionProperty = new(StringComparer.Ordinal)
        {
            { "none",      "none" },
            { "all",       "all" },
            { "DEFAULT",   "opacity, background-color, border-color, color, box-shadow, transform, filter" },
            { "colors",    "color, background-color, border-color" },
            { "opacity",   "opacity" },
            { "shadow",    "box-shadow" },
            { "transform", "transform" }
        };

        // === Transforms ===
        // s&box: transform supports rotate/scale/translate/skew via CSS

        public static readonly Dictionary<string, string> Rotate = new(StringComparer.Ordinal)
        {
            { "0",   "0deg" },
            { "1",   "1deg" },
            { "2",   "2deg" },
            { "3",   "3deg" },
            { "6",   "6deg" },
            { "12",  "12deg" },
            { "45",  "45deg" },
            { "90",  "90deg" },
            { "180", "180deg" }
        };

        public static readonly Dictionary<string, string> Scale = new(StringComparer.Ordinal)
        {
            { "0",   "0" },
            { "50",  ".5" },
            { "75",  ".75" },
            { "90",  ".9" },
            { "95",  ".95" },
            { "100", "1" },
            { "105", "1.05" },
            { "110", "1.1" },
            { "125", "1.25" },
            { "150", "1.5" }
        };

        public static readonly Dictionary<string, string> Skew = new(StringComparer.Ordinal)
        {
            { "0",  "0deg" },
            { "1",  "1deg" },
            { "2",  "2deg" },
            { "3",  "3deg" },
            { "6",  "6deg" },
            { "12", "12deg" }
        };

        public static readonly Dictionary<string, string> Translate = new(Spacing, StringComparer.Ordinal)
        {
            { "1/2",  "50%" },
            { "1/3",  "33.333333%" },
            { "2/3",  "66.666667%" },
            { "1/4",  "25%" },
            { "2/4",  "50%" },
            { "3/4",  "75%" },
            { "full", "100%" }
        };

        // s&box: transform-origin-x/y: Length
        public static readonly Dictionary<string, string> TransformOrigin = new(StringComparer.Ordinal)
        {
            { "center",       "center" },
            { "top",          "top" },
            { "top-right",    "top right" },
            { "right",        "right" },
            { "bottom-right", "bottom right" },
            { "bottom",       "bottom" },
            { "bottom-left",  "bottom left" },
            { "left",         "left" },
            { "top-left",     "top left" }
        };

        // s&box: filter-drop-shadow — same format as box-shadow
        // Using rgba() — modern rgb(X X X / A) syntax not supported by s&box
        public static readonly Dictionary<string, string> DropShadow = new(StringComparer.Ordinal)
        {
            { "sm",      "0 1px 1px rgba(0,0,0,0.05)" },
            { "DEFAULT", "0 1px 2px rgba(0,0,0,0.1)" },
            { "md",      "0 4px 3px rgba(0,0,0,0.07)" },
            { "lg",      "0 10px 8px rgba(0,0,0,0.04)" },
            { "xl",      "0 20px 13px rgba(0,0,0,0.03)" },
            { "2xl",     "0 25px 25px rgba(0,0,0,0.15)" },
            { "none",    "0 0 rgba(0,0,0,0)" }
        };

        // === Sizes ===

        public static readonly Dictionary<string, string> Height = new(Spacing, StringComparer.Ordinal)
        {
            { "auto",        "auto" },
            { "1/2",         "50%" },
            { "1/3",         "33.333333%" },
            { "2/3",         "66.666667%" },
            { "1/4",         "25%" },
            { "2/4",         "50%" },
            { "3/4",         "75%" },
            { "1/5",         "20%" },
            { "2/5",         "40%" },
            { "3/5",         "60%" },
            { "4/5",         "80%" },
            { "1/6",         "16.666667%" },
            { "2/6",         "33.333333%" },
            { "3/6",         "50%" },
            { "4/6",         "66.666667%" },
            { "5/6",         "83.333333%" },
            { "full",        "100%" },
            { "screen",      "100vh" },
            { "min",         "min-content" },
            { "max",         "max-content" }
        };

        public static readonly Dictionary<string, string> Inset = new(Spacing, StringComparer.Ordinal)
        {
            { "auto", "auto" },
            { "1/2", "50%" },
            { "1/3", "33.333333%" },
            { "2/3", "66.666667%" },
            { "1/4", "25%" },
            { "2/4", "50%" },
            { "3/4", "75%" },
            { "full", "100%" }
        };

        public static readonly Dictionary<string, string> MaxHeight = new(Spacing, StringComparer.Ordinal)
        {
            { "none",   "none" },
            { "full",   "100%" },
            { "screen", "100vh" },
            { "min",    "min-content" },
            { "max",    "max-content" }
        };

        public static readonly Dictionary<string, string> MaxWidth = new(Spacing, StringComparer.Ordinal)
        {
            { "none",  "none" },
            { "xs",    "20rem" },
            { "sm",    "24rem" },
            { "md",    "28rem" },
            { "lg",    "32rem" },
            { "xl",    "36rem" },
            { "2xl",   "42rem" },
            { "3xl",   "48rem" },
            { "4xl",   "56rem" },
            { "5xl",   "64rem" },
            { "6xl",   "72rem" },
            { "7xl",   "80rem" },
            { "full",  "100%" },
            { "min",   "min-content" },
            { "max",   "max-content" }
        };

        public static readonly Dictionary<string, string> MinHeight = new(Spacing, StringComparer.Ordinal)
        {
            { "auto",   "auto" },
            { "full",   "100%" },
            { "screen", "100vh" },
            { "min",    "min-content" },
            { "max",    "max-content" }
        };

        public static readonly Dictionary<string, string> MinWidth = new(Spacing, StringComparer.Ordinal)
        {
            { "auto", "auto" },
            { "full", "100%" },
            { "min",  "min-content" },
            { "max",  "max-content" }
        };

        public static readonly Dictionary<string, string> Size = new(Spacing, StringComparer.Ordinal)
        {
            { "auto",  "auto" },
            { "1/2",   "50%" },
            { "1/3",   "33.333333%" },
            { "2/3",   "66.666667%" },
            { "1/4",   "25%" },
            { "2/4",   "50%" },
            { "3/4",   "75%" },
            { "1/5",   "20%" },
            { "2/5",   "40%" },
            { "3/5",   "60%" },
            { "4/5",   "80%" },
            { "1/6",   "16.666667%" },
            { "2/6",   "33.333333%" },
            { "3/6",   "50%" },
            { "4/6",   "66.666667%" },
            { "5/6",   "83.333333%" },
            { "1/12",  "8.333333%" },
            { "2/12",  "16.666667%" },
            { "3/12",  "25%" },
            { "4/12",  "33.333333%" },
            { "5/12",  "41.666667%" },
            { "6/12",  "50%" },
            { "7/12",  "58.333333%" },
            { "8/12",  "66.666667%" },
            { "9/12",  "75%" },
            { "10/12", "83.333333%" },
            { "11/12", "91.666667%" },
            { "full",  "100%" },
            { "min",   "min-content" },
            { "max",   "max-content" }
        };

        public static readonly Dictionary<string, string> Width = new(Spacing, StringComparer.Ordinal)
        {
            { "auto",   "auto" },
            { "1/2",    "50%" },
            { "1/3",    "33.333333%" },
            { "2/3",    "66.666667%" },
            { "1/4",    "25%" },
            { "2/4",    "50%" },
            { "3/4",    "75%" },
            { "1/5",    "20%" },
            { "2/5",    "40%" },
            { "3/5",    "60%" },
            { "4/5",    "80%" },
            { "1/6",    "16.666667%" },
            { "2/6",    "33.333333%" },
            { "3/6",    "50%" },
            { "4/6",    "66.666667%" },
            { "5/6",    "83.333333%" },
            { "1/12",   "8.333333%" },
            { "2/12",   "16.666667%" },
            { "3/12",   "25%" },
            { "4/12",   "33.333333%" },
            { "5/12",   "41.666667%" },
            { "6/12",   "50%" },
            { "7/12",   "58.333333%" },
            { "8/12",   "66.666667%" },
            { "9/12",   "75%" },
            { "10/12",  "83.333333%" },
            { "11/12",  "91.666667%" },
            { "full",   "100%" },
            { "screen", "100vw" },
            { "min",    "min-content" },
            { "max",    "max-content" }
        };

        // === Miscellaneous ===

        public static readonly Dictionary<string, string> Order = new(StringComparer.Ordinal)
        {
            { "first", "-9999" },
            { "last", "9999" },
            { "none", "0" },
            { "1", "1" }, { "2", "2" }, { "3", "3" }, { "4", "4" },
            { "5", "5" }, { "6", "6" }, { "7", "7" }, { "8", "8" },
            { "9", "9" }, { "10", "10" }, { "11", "11" }, { "12", "12" }
        };

        // s&box: text-decoration-thickness: Length
        public static readonly Dictionary<string, string> TextDecorationThickness = new(StringComparer.Ordinal)
        {
            { "auto", "auto" },
            { "0",    "0px" },
            { "1",    "1px" },
            { "2",    "2px" },
            { "4",    "4px" },
            { "8",    "8px" }
        };

        // s&box: text-decoration-underline-offset: Length
        public static readonly Dictionary<string, string> TextUnderlineOffset = new(StringComparer.Ordinal)
        {
            { "auto", "auto" },
            { "0",    "0px" },
            { "1",    "1px" },
            { "2",    "2px" },
            { "4",    "4px" },
            { "8",    "8px" }
        };


        // s&box: z-index: int (no 'auto' support)
        public static readonly Dictionary<string, string> ZIndex = new(StringComparer.Ordinal)
        {
            { "0",  "0" },
            { "10", "10" },
            { "20", "20" },
            { "30", "30" },
            { "40", "40" },
            { "50", "50" }
        };
    }
}
