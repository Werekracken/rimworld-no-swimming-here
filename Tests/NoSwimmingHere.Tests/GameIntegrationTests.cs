using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Xml.Linq;
using System.Xml.XPath;
using Xunit;

namespace NoSwimmingHere.Tests
{
    /// <summary>
    /// Integration tests: they check what the mod assumes about RimWorld and Odyssey that the C#
    /// compiler can't check: the swimming search it stands in for, the XML it patches, how the game
    /// groups water, and the pictures it loads. Run these after every game update.
    ///
    /// They read the installed game's files without running it. Where RimWorld isn't installed
    /// (such as GitHub CI) they're skipped. Set RIMWORLD_DIR if it's installed somewhere other
    /// than the default Steam folder.
    /// </summary>
    [Trait("Category", "Integration")]
    public class GameIntegrationTests
    {
        private const string SwimmingJoyGiver = "RimWorld.JoyGiver_GoSwimming";

        private static readonly string Data = Path.Combine(GameInstall.Dir, "Data");

        /// <summary>
        /// JoyGiver_GoSwimmingWhereAllowed repeats this search with disallowed water left out. If
        /// the game's version gains or loses a rule, the mod's version needs the same change.
        /// </summary>
        [RimWorldFact]
        public void Odysseys_search_for_somewhere_to_swim_has_not_changed()
        {
            var expected = new[]
            {
                "CellFinder::TryFindClosestRegionWith",
                "ForbidUtility::IsForbiddenEntirely",
                "GameConditionManager::AllowEnjoyableOutsideNow",
                "GenGrid::Standable",
                "GridsUtility::Fogged",
                "GridsUtility::GetTerrain",
                "JobMaker::MakeJob",
                "JoyGiver_GoSwimming::HappyToSwimOutsideOnMap",
                "MapTemperature::get_OutdoorTemp",
                "ModLister::CheckOdyssey",
                "Pawn::get_ConcernedByVacuum",
                "PawnUtility::KnownDangerAt",
                "PawnUtility::WillSoonHaveBasicNeed",
                "RCellFinder::TryFindRandomCellInRegionUnforbidden",
                "RegionAndRoomQuery::GetRegion",
                "Room::get_PsychologicallyOutdoors",
                "Room::get_Temperature",
                "Room::get_Vacuum",
                "SwimPathFinder::TryFindSwimPath",
                "TerrainDef::get_IsWater",
                "TraverseParms::For",
            };
            // Leave out the plumbing: constructors, lists, conversions, and looking up the map or room.
            string[] plumbing = { "::.ctor", "::op_Implicit", "::get_Item", "::get_Count", "::Add", "::get_Map", "::get_Biome", "::get_Room" };
            var actual = GameCode.Instance.CallsInTypeAndNested(SwimmingJoyGiver)
                .Where(call => !plumbing.Any(p => call.EndsWith(p, StringComparison.Ordinal)) && !call.Contains("__", StringComparison.Ordinal))
                .OrderBy(call => call, StringComparer.Ordinal);

            Assert.Equal(expected, actual);
        }

        [RimWorldFact]
        public void Odyssey_still_wants_10_degrees_and_less_than_half_vacuum()
        {
            // 0.05 is how close to tired or hungry a pawn can be, which the mod leaves at the same default.
            var numbers = GameCode.Instance.MethodsInTypeAndNested(SwimmingJoyGiver).SelectMany(m => m.FloatConstants).Distinct().Order();
            Assert.Equal(new[] { 0f, 0.05f, 0.5f, 10f }, numbers);
        }

        [RimWorldTheory]
        [InlineData("JoyGiver_GoSwimming.xml", "JoyGiver_GoSwimming")]
        [InlineData("Orders_NoSwimming.xml", "Designator_Forbid")]
        public void Each_patch_finds_the_one_place_it_changes(string patchFile, string expectedContent)
        {
            string xpath = XDocument.Load(Path.Combine(RepoRoot.Path, "Patches", patchFile)).Descendants("xpath").Single().Value;
            var target = Assert.Single(GameDefFiles().SelectMany(file => XDocument.Load(file).XPathSelectElements(xpath)));
            Assert.Contains(expectedContent, target.Value);
        }

        /// <summary>The README says which waters count as one body. It follows from these types.</summary>
        [RimWorldTheory]
        [InlineData("WaterShallow", "Freshwater")]
        [InlineData("WaterDeep", "Freshwater")]
        [InlineData("WaterMovingShallow", "Freshwater")]
        [InlineData("WaterMovingChestDeep", "Freshwater")]
        [InlineData("Marsh", "Freshwater")]
        [InlineData("WaterOceanShallow", "Saltwater")]
        [InlineData("WaterOceanDeep", "Saltwater")]
        [InlineData("HotSpring", "Other")]
        [InlineData("ToxicWaterShallow", "Other")]
        public void The_game_groups_water_the_way_the_README_says(string terrain, string waterBodyType)
        {
            Assert.Equal(waterBodyType, TerrainValue(terrain, "waterBodyType"));
        }

        /// <summary>
        /// The README and the Workshop page say colonists can't swim in deep water, and can in the
        /// rest. It follows from this, because the swimming search needs cells that can be stood on.
        /// </summary>
        [RimWorldTheory]
        [InlineData("WaterDeep", true)]
        [InlineData("WaterOceanDeep", true)]
        [InlineData("WaterMovingChestDeep", false)]
        [InlineData("WaterShallow", false)]
        [InlineData("Marsh", false)]
        [InlineData("HotSpring", false)]
        public void Only_deep_water_is_impassable(string terrain, bool impassable)
        {
            Assert.Equal(impassable, TerrainValue(terrain, "passability") == "Impassable");
        }

        [RimWorldFact]
        public void The_pictures_the_mod_borrows_from_the_game_still_exist()
        {
            var names = Directory.EnumerateFiles(Data, "Assets.zip", SearchOption.AllDirectories)
                .Append(Path.Combine(GameInstall.Dir, "Assets.zip"))
                .Where(File.Exists)
                .SelectMany(pack =>
                {
                    using var zip = ZipFile.OpenRead(pack);
                    return zip.Entries.Select(e => e.FullName).ToList();
                })
                .ToList();

            var textures = ModText.TexturesUsedInCode();
            Assert.NotEmpty(textures);
            // The base game's own pictures are under Resources/, and the expansions' aren't.
            Assert.All(textures, texture => Assert.Contains(names, name =>
                name.StartsWith($"Textures/{texture}.", StringComparison.Ordinal)
                || name.StartsWith($"Resources/Textures/{texture}.", StringComparison.Ordinal)));
        }

        /// <summary>RimWorld ignores a translation folder whose name it doesn't recognize.</summary>
        [RimWorldFact]
        public void Translation_folders_are_named_like_the_games_languages()
        {
            var known = new HashSet<string>(StringComparer.Ordinal);
            foreach (string entry in Directory.EnumerateFileSystemEntries(Path.Combine(Data, "Core", "Languages")))
            {
                string name = Path.GetFileName(entry);
                if (name.EndsWith(".tar", StringComparison.OrdinalIgnoreCase))
                {
                    name = name[..^4];
                }
                known.Add(name);
                // The game also accepts the short form: "French" for "French (Français)".
                int paren = name.IndexOf(" (", StringComparison.Ordinal);
                if (paren > 0)
                {
                    known.Add(name[..paren]);
                }
            }

            var unknown = ModText.Translations().Where(lang => !known.Contains(lang)).ToList();
            Assert.True(unknown.Count == 0, "RimWorld won't recognize: " + string.Join(", ", unknown));
        }

        /// <summary>A value from a terrain's XML, or from the closest parent that has it. Null if none does.</summary>
        private static string TerrainValue(string terrain, string element)
        {
            var terrains = GameDefFiles()
                .Where(file => file.Contains("TerrainDefs", StringComparison.Ordinal))
                .SelectMany(file => XDocument.Load(file).Root.Elements("TerrainDef"))
                .ToList();

            var def = terrains.Single(t => t.Element("defName")?.Value == terrain);
            while (def.Element(element) == null && def.Attribute("ParentName") is { } parent)
            {
                def = terrains.Single(t => t.Attribute("Name")?.Value == parent.Value);
            }
            return def.Element(element)?.Value;
        }

        private static IEnumerable<string> GameDefFiles()
        {
            return new[] { "Core", "Odyssey" }
                .SelectMany(part => Directory.EnumerateFiles(Path.Combine(Data, part, "Defs"), "*.xml", SearchOption.AllDirectories));
        }
    }
}
