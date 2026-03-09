
namespace Tailbox.Compiler
{
    /// <summary>
    /// Contract for Tailbox CSS utility plugins.
    /// </summary>
    public interface ICompilerPlugin
    {
        /// <summary>
        /// Unique plugin identifier (e.g., "display").
        /// </summary>
        string Name { get; }

        /// <summary>
        /// Parses a utility class name and generates the corresponding CSS rule.
        /// Returns the CSS property string if handled, or null.
        /// </summary>
        string Parse(string className);
    }
}
