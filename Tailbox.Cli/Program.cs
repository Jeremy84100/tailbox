using System;
using System.IO;
using System.Linq;
using System.Threading;
using System.Text;
using System.Text.RegularExpressions;

namespace Tailbox.Cli
{
    class Program
    {
        static void Main(string[] args)
        {
            Console.WriteLine("==================================================");
            Console.WriteLine("   🚀 TAILBOX CLI WATCHER (C# STANDALONE) 🚀   ");
            Console.WriteLine("==================================================");

            // Smart detection of the project directory based on where the CLI was called
            string currentDir = Directory.GetCurrentDirectory();
            string gameDir = FindProjectRoot(currentDir);
            
            bool isSboxProject = Directory.GetFiles(gameDir, "*.sbproj").Length > 0;
            if (!isSboxProject)
            {
                Console.ForegroundColor = ConsoleColor.Yellow;
                Console.WriteLine($"[Avertissement] Aucun fichier .sbproj trouvé dans {gameDir}.");
                Console.WriteLine("Tailbox surveillera ce dossier, mais assurez-vous d'être à la racine de votre projet s&box.");
                Console.ResetColor();
            }

            Console.WriteLine($"[Tailbox CLI] Surveillance du projet : {gameDir}");
            Console.WriteLine("[Tailbox CLI] Appuyez sur R pour lancer une compilation forcée, ou sur Q pour quitter.");

            // Create initial compilation
            CompileWorkspace(gameDir);

            // Setup watcher
            using var watcher = new FileSystemWatcher(Path.Combine(gameDir, "Code"));
            watcher.IncludeSubdirectories = true;
            watcher.Filter = "*.*";
            watcher.NotifyFilter = NotifyFilters.LastWrite | NotifyFilters.FileName | NotifyFilters.CreationTime;

            DateTime lastCompile = DateTime.MinValue;

            FileSystemEventHandler onFileEvent = (sender, e) =>
            {
                if (!e.FullPath.EndsWith(".razor", StringComparison.OrdinalIgnoreCase) &&
                    !e.FullPath.EndsWith(".cs", StringComparison.OrdinalIgnoreCase))
                    return;

                if ((DateTime.Now - lastCompile).TotalMilliseconds < 500)
                    return; // Debounce

                lastCompile = DateTime.Now;
                CompileWorkspace(gameDir, Path.GetFileName(e.FullPath));
            };

            watcher.Changed += onFileEvent;
            watcher.Created += onFileEvent;
            watcher.Renamed += (sender, e) => onFileEvent(sender, e);
            watcher.EnableRaisingEvents = true;

            while (true)
            {
                var input = Console.ReadKey(true).Key;
                if (input == ConsoleKey.Q) break;
                if (input == ConsoleKey.R) CompileWorkspace(gameDir);
            }
        }

        static string FindProjectRoot(string startDir)
        {
            var dir = new DirectoryInfo(startDir);
            while (dir != null)
            {
                if (dir.GetFiles("*.sbproj").Length > 0)
                {
                    return dir.FullName;
                }
                dir = dir.Parent;
            }
            return startDir; // Fallback to current dir if not found
        }

        static void CompileWorkspace(string gameDir, string triggerFile = null)
        {
            try
            {
                var watch = System.Diagnostics.Stopwatch.StartNew();

                // ═══════════════════════════════════════════════════════════
                // Step 1: Parse globals.scss for theme colors (CRITICAL)
                // ═══════════════════════════════════════════════════════════
                string globalsPath = FindGlobalsScss(gameDir);
                if (globalsPath != null)
                {
                    string scssContent = SafeReadFile(globalsPath);
                    Tailbox.Compiler.ThemeParser.ParseAndInject(scssContent);
                }
                else
                {
                    Console.ForegroundColor = ConsoleColor.Yellow;
                    Console.WriteLine("[Tailbox CLI] ⚠ Aucun fichier globals.scss trouvé. Les couleurs de thème ne seront pas disponibles.");
                    Console.ResetColor();
                }

                // ═══════════════════════════════════════════════════════════
                // Step 2: Extract all Tailbox classes from .razor and .cs
                // ═══════════════════════════════════════════════════════════
                var extracted = new System.Collections.Concurrent.ConcurrentDictionary<string, byte>(StringComparer.Ordinal);
                
                string[] files = Directory.GetFiles(Path.Combine(gameDir, "Code"), "*.razor", SearchOption.AllDirectories)
                         .Concat(Directory.GetFiles(Path.Combine(gameDir, "Code"), "*.cs", SearchOption.AllDirectories)).ToArray();

                foreach (var file in files)
                {
                    string content = SafeReadFile(file);
                    if (content == null) continue;
                    Tailbox.Compiler.Extractor.ExtractClassesConcurrent(content, extracted);
                }

                var candidates = new System.Collections.Generic.HashSet<string>(extracted.Keys);

                // ═══════════════════════════════════════════════════════════
                // Step 3: Multi-Scope Compilation (mirrors CompileFromExtracted)
                // ═══════════════════════════════════════════════════════════
                var sb = new StringBuilder(32768);
                sb.AppendLine("/* Tailbox Auto-Generated Multi-Scope Stylesheet */");
                sb.AppendLine("/* Preflight */").AppendLine(Tailbox.Compiler.Preflight.GetCss());

                var compileLight = new Tailbox.Compiler.TailboxEngine();

                // 1. Root Light Theme (Base)
                Tailbox.Compiler.ThemeParser.SetColorTheme(""); // Reset to default
                Tailbox.Compiler.ThemeParser.CurrentColors = Tailbox.Compiler.ThemeParser.LightThemeColors;
                Tailbox.Compiler.ThemeParser.ApplyColorsToTheme(Tailbox.Compiler.ThemeParser.LightThemeColors);
                string baseLightCss = compileLight.Compile(candidates, "");
                var baseLightDeclarations = new System.Collections.Generic.Dictionary<string, string>(compileLight.LastDeclarations);

                sb.AppendLine("/* Light Theme (Base) */").AppendLine(baseLightCss);

                // 2. Default Dark Theme (.dark)
                Tailbox.Compiler.ThemeParser.CurrentColors = Tailbox.Compiler.ThemeParser.DarkThemeColors;
                Tailbox.Compiler.ThemeParser.ApplyColorsToTheme(Tailbox.Compiler.ThemeParser.DarkThemeColors);
                string defaultDarkCss = compileLight.CompileDarkOverrides(candidates, ".dark ", baseLightDeclarations);

                sb.AppendLine("/* Dark Theme */").AppendLine(defaultDarkCss);

                // 3. Custom Color Themes (.theme-name, .theme-name.dark)
                foreach (var themeName in Tailbox.Compiler.ThemeParser.AvailableThemes)
                {
                    if (string.IsNullOrEmpty(themeName)) continue;

                    Tailbox.Compiler.ThemeParser.SetColorTheme(themeName);

                    // Custom Light Pass
                    Tailbox.Compiler.ThemeParser.CurrentColors = Tailbox.Compiler.ThemeParser.LightThemeColors;
                    Tailbox.Compiler.ThemeParser.ApplyColorsToTheme(Tailbox.Compiler.ThemeParser.LightThemeColors);
                    string customLightCss = compileLight.CompileDarkOverrides(candidates, $".{themeName} ", baseLightDeclarations);
                    sb.AppendLine($"/* Custom Theme: {themeName} (Light) */").AppendLine(customLightCss);

                    // Custom Dark Pass
                    Tailbox.Compiler.ThemeParser.CurrentColors = Tailbox.Compiler.ThemeParser.DarkThemeColors;
                    Tailbox.Compiler.ThemeParser.ApplyColorsToTheme(Tailbox.Compiler.ThemeParser.DarkThemeColors);
                    string customDarkCss = compileLight.CompileDarkOverrides(candidates, $".{themeName}.dark ", baseLightDeclarations);
                    sb.AppendLine($"/* Custom Theme: {themeName} (Dark) */").AppendLine(customDarkCss);
                }

                // ═══════════════════════════════════════════════════════════
                // Step 4: Write the output file
                // ═══════════════════════════════════════════════════════════
                string outPath = Path.Combine(gameDir, "Code", "main.scss");
                File.WriteAllText(outPath, sb.ToString());
                
                watch.Stop();
                Console.ForegroundColor = ConsoleColor.Green;
                string trigger = triggerFile != null ? $" ({triggerFile})" : "";
                Console.WriteLine($"[Tailbox CLI] ✅ main.scss mis à jour en {watch.ElapsedMilliseconds}ms ({sb.Length} chars){trigger}");
                Console.ResetColor();
            }
            catch (Exception ex)
            {
                Console.ForegroundColor = ConsoleColor.Red;
                Console.WriteLine($"[Tailbox CLI] ❌ Erreur de compilation : {ex.Message}");
                Console.ResetColor();
            }
        }

        static string FindGlobalsScss(string gameDir)
        {
            string codePath = Path.Combine(gameDir, "Code");
            if (!Directory.Exists(codePath)) return null;

            // Search for globals.scss or shadcn-globals.scss
            var scssFiles = Directory.GetFiles(codePath, "*.scss", SearchOption.AllDirectories);
            foreach (var f in scssFiles)
            {
                string name = Path.GetFileName(f);
                if (name.Equals("globals.scss", StringComparison.OrdinalIgnoreCase) ||
                    name.Equals("shadcn-globals.scss", StringComparison.OrdinalIgnoreCase))
                {
                    return f;
                }
            }
            return null;
        }

        static string SafeReadFile(string path, int maxRetries = 3)
        {
            for (int i = 0; i < maxRetries; i++)
            {
                try
                {
                    using var fs = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
                    using var sr = new StreamReader(fs);
                    return sr.ReadToEnd();
                }
                catch (IOException)
                {
                    if (i == maxRetries - 1) return null;
                    Thread.Sleep(50 * (i + 1)); // 50ms, 100ms, 150ms
                }
            }
            return null;
        }
    }
}
