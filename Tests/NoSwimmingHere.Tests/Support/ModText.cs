using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Xml.Linq;

namespace NoSwimmingHere.Tests
{
    /// <summary>Reads the mod's text from the repo.</summary>
    internal static class ModText
    {
        public const string SourceLanguage = "English";

        private static readonly string LanguagesDir = Path.Combine(RepoRoot.Path, "Languages");

        /// <summary>The translation folders under Languages/, not counting English.</summary>
        public static IEnumerable<string> Translations()
        {
            return Directory.Exists(LanguagesDir)
                ? Directory.EnumerateDirectories(LanguagesDir).Select(Path.GetFileName).Where(name => name != SourceLanguage).OrderBy(n => n)
                : Enumerable.Empty<string>();
        }

        /// <summary>Keyed text for a language: key to text. Empty if it has none.</summary>
        public static Dictionary<string, string> Keyed(string language)
        {
            string dir = Path.Combine(LanguagesDir, language, "Keyed");
            var result = new Dictionary<string, string>();
            if (!Directory.Exists(dir))
            {
                return result;
            }
            foreach (string file in Directory.EnumerateFiles(dir, "*.xml"))
            {
                foreach (var element in XDocument.Load(file).Root.Elements())
                {
                    result[element.Name.LocalName] = element.Value;
                }
            }
            return result;
        }

        /// <summary>The mod's C# files.</summary>
        public static IEnumerable<string> SourceFiles()
        {
            return Directory.EnumerateFiles(Path.Combine(RepoRoot.Path, "Source", "NoSwimmingHere"), "*.cs", SearchOption.AllDirectories)
                .Where(f => !f.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}", StringComparison.Ordinal));
        }

        /// <summary>The game pictures the code loads, as texture paths.</summary>
        public static List<string> TexturesUsedInCode()
        {
            return SourceFiles()
                .SelectMany(f => Regex.Matches(File.ReadAllText(f), "ContentFinder<Texture2D>.Get\\(\"([^\"]+)\"\\)").Select(m => m.Groups[1].Value))
                .ToList();
        }

        /// <summary>
        /// The arguments a text uses, such as "0" for {0} and "PAWN" for {PAWN_nameDef} or
        /// {PAWN_pronoun}. RimWorld lets a translation use any form of an argument, so only the
        /// argument name before the first underscore matters.
        /// </summary>
        public static HashSet<string> Arguments(string text)
        {
            return Regex.Matches(text, @"\{([A-Za-z0-9]+)[^}]*\}")
                .Select(m => m.Groups[1].Value)
                .ToHashSet(StringComparer.Ordinal);
        }
    }
}
