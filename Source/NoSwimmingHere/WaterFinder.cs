using System.Collections.Generic;
using Verse;

namespace NoSwimmingHere
{
    /// <summary>Finds water, the parts of it that can be swum in, and all the cells of a body of water.</summary>
    public static class WaterFinder
    {
        /// <summary>
        /// The water at a cell, or null if there's none. Looks under bridges and thin ice, so a
        /// river stays one body when it's bridged or partly frozen.
        /// </summary>
        public static TerrainDef WaterAt(Map map, IntVec3 c)
        {
            TerrainGrid grid = map.terrainGrid;
            TerrainDef terrain = grid.FoundationAt(c) != null ? grid.BaseTerrainAt(c) : grid.TerrainAt(c);
            if (terrain.temporary)
            {
                // Thin ice covers water. Floodwater covers dry land, so there the flood itself is the water.
                TerrainDef under = grid.TerrainAtIgnoreTemp(map.cellIndices.CellToIndex(c));
                if (IsWater(under))
                {
                    terrain = under;
                }
            }
            return IsWater(terrain) ? terrain : null;
        }

        /// <summary>
        /// Whether Odyssey lets anyone swim for recreation at a cell, which must be on the map.
        /// Not in deep, toxic, frozen, bridged, or undiscovered water.
        /// </summary>
        public static bool IsSwimmable(Map map, IntVec3 c)
        {
            TerrainDef terrain = c.GetTerrain(map);
            return terrain.IsWater && terrain.toxicBuildupFactor == 0f && c.Standable(map) && !c.Fogged(map);
        }

        /// <summary>
        /// Every cell of the body of water at a cell: connected water of the same type (fresh,
        /// salt, or other), which is how Odyssey groups water too. Water that has no type, such as
        /// floodwater and some modded water, forms bodies of its own. Empty if there's no water.
        ///
        /// It asks the map directly instead of Odyssey's WaterBody objects, because those don't
        /// cover water without a type.
        /// </summary>
        /// <param name="map">The map to look at.</param>
        /// <param name="root">The cell to start from.</param>
        /// <param name="sameTerrainOnly">Stop where the terrain changes, such as from marsh to shallow water.</param>
        public static List<IntVec3> BodyAt(Map map, IntVec3 root, bool sameTerrainOnly)
        {
            var cells = new List<IntVec3>();
            TerrainDef rootWater = WaterAt(map, root);
            if (rootWater == null)
            {
                return cells;
            }
            WaterBodyType type = root.GetWaterBodyType(map);
            map.floodFiller.FloodFill(
                root,
                (IntVec3 c) =>
                {
                    TerrainDef water = WaterAt(map, c);
                    return water != null && c.GetWaterBodyType(map) == type && (!sameTerrainOnly || water == rootWater);
                },
                (IntVec3 c) => cells.Add(c));
            return cells;
        }

        private static bool IsWater(TerrainDef terrain) => terrain.IsWater || terrain.waterBodyType != WaterBodyType.None;
    }
}
