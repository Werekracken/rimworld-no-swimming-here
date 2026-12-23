using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using Xunit;

namespace NoSwimmingHere.Tests
{
    /// <summary>
    /// Checks the mod's XML and text against its code, without RimWorld. These catch mistakes
    /// that otherwise only show up in-game: a broken XML file, or a text key that's missing
    /// (the player sees the raw key) or left over.
    /// </summary>
    public class ModContentTests
    {
        // Keys passed to Scribe for saving, which look like text keys but aren't.
        private static readonly HashSet<string> SaveKeys = new() { "NSH_noSwimCells" };

        private static readonly string Root = RepoRoot.Path;

        public static IEnumerable<object[]> XmlFiles()
        {
            return new[] { "About", "Patches", "Languages" }
                .SelectMany(dir => Directory.EnumerateFiles(Path.Combine(Root, dir), "*.xml", SearchOption.AllDirectories))
                .Select(path => new object[] { Path.GetRelativePath(Root, path) });
        }

        [Theory]
        [MemberData(nameof(XmlFiles))]
        public void Every_xml_file_is_well_formed(string relativePath)
        {
            XDocument.Load(Path.Combine(Root, relativePath));
        }

        // English is the source language: the reference for every translation, and what the
        // game shows for any text a translation leaves out. So these two check English only.

        [Fact]
        public void Every_text_key_the_code_uses_exists_in_English()
        {
            var missing = KeysUsedInCode().Except(EnglishKeys()).OrderBy(k => k).ToList();
            Assert.True(missing.Count == 0, "Missing from Languages/English: " + string.Join(", ", missing));
        }

        [Fact]
        public void Every_English_text_key_is_used_by_the_code()
        {
            var unused = EnglishKeys().Except(KeysUsedInCode()).OrderBy(k => k).ToList();
            Assert.True(unused.Count == 0, "Not used by the code: " + string.Join(", ", unused));
        }

        [Fact]
        public void About_xml_declares_the_essentials()
        {
            var about = XDocument.Load(Path.Combine(Root, "About", "About.xml")).Root;

            Assert.Equal("No Swimming Here", about.Element("name")?.Value);
            Assert.Equal("Werekracken.NoSwimmingHere", about.Element("packageId")?.Value);
            Assert.Contains("1.7", about.Element("supportedVersions").Elements("li").Select(e => e.Value));
            Assert.Contains("Ludeon.RimWorld.Odyssey",
                about.Element("modDependencies").Elements("li").Select(e => e.Element("packageId")?.Value));
            Assert.Contains("Ludeon.RimWorld.Odyssey", about.Element("loadAfter").Elements("li").Select(e => e.Value));
        }

        [Fact]
        public void The_mod_icon_is_the_tools_icon_which_the_integration_tests_check()
        {
            string icon = XDocument.Load(Path.Combine(Root, "About", "About.xml")).Root.Element("modIconPath")?.Value;
            Assert.Contains(icon, ModText.TexturesUsedInCode());
        }

        [Fact]
        public void The_changelog_covers_the_current_version()
        {
            string version = XDocument.Load(Path.Combine(Root, "About", "About.xml")).Root.Element("modVersion")?.Value;
            Assert.Contains($"## {version}", File.ReadAllLines(Path.Combine(Root, "CHANGELOG.md")));
        }

        [Theory]
        [InlineData("JoyGiver_GoSwimming.xml")]
        [InlineData("Orders_NoSwimming.xml")]
        public void The_patches_name_classes_that_exist(string file)
        {
            string text = File.ReadAllText(Path.Combine(Root, "Patches", file));
            string className = Regex.Match(text, @">NoSwimmingHere\.(\w+)<").Groups[1].Value;

            Assert.NotEqual("", className);
            Assert.Contains(ModText.SourceFiles(), source => Regex.IsMatch(File.ReadAllText(source), $@"\bclass\s+{className}\b"));
        }

        private static HashSet<string> KeysUsedInCode()
        {
            var keys = ModText.SourceFiles()
                .SelectMany(f => Regex.Matches(File.ReadAllText(f), "\"(NSH_[A-Za-z0-9_]+)\"").Select(m => m.Groups[1].Value))
                .ToHashSet();
            keys.ExceptWith(SaveKeys);
            return keys;
        }

        private static HashSet<string> EnglishKeys() => ModText.Keyed(ModText.SourceLanguage).Keys.ToHashSet();
    }
}
