using System.Collections.Generic;
using System.Linq;
using Verse;

namespace NoSwimmingHere
{
    /// <summary>
    /// Remembers where swimming is disallowed on a map, and saves it. RimWorld adds one to every
    /// map by itself, including the maps of existing saves.
    ///
    /// It remembers cells, not bodies of water: the game merges and splits bodies as terrain
    /// changes, so they can't be saved reliably. A cell stays marked while it's dried up, frozen,
    /// or bridged, so the setting is still there when the water comes back.
    /// </summary>
    public class NoSwimMap : MapComponent
    {
        private BoolGrid cells;

        public NoSwimMap(Map map) : base(map)
        {
            cells = new BoolGrid(map);
            Highlight = new NoSwimHighlight(this);
        }

        /// <summary>Whether swimming is disallowed anywhere on the map.</summary>
        public bool Any => cells.TrueCount > 0;

        public NoSwimHighlight Highlight { get; }

        /// <summary>Whether swimming is disallowed at a cell, which must be on the map.</summary>
        public bool IsDisallowed(IntVec3 c) => cells[c];

        public void SetDisallowed(List<IntVec3> water, bool disallowed)
        {
            foreach (IntVec3 c in water)
            {
                cells[c] = disallowed;
            }
            Highlight.Refresh();
        }

        /// <summary>Allows swimming in this water, and disallows it in all other water on the map.</summary>
        public void AllowOnly(List<IntVec3> water)
        {
            foreach (IntVec3 c in map.AllCells)
            {
                if (WaterFinder.WaterAt(map, c) != null)
                {
                    cells[c] = true;
                }
            }
            SetDisallowed(water, false);
        }

        public void AllowEverywhere()
        {
            cells.Clear();
            Highlight.Refresh();
        }

        /// <summary>
        /// Whether swimming is allowed in this water and disallowed in all other water on the map.
        /// Not if nothing is disallowed, even if this is the only water there is.
        /// </summary>
        public bool IsOnlyAllowed(List<IntVec3> water)
        {
            return Any
                && !water.Any(IsDisallowed)
                && map.AllCells.Count(c => !IsDisallowed(c) && WaterFinder.WaterAt(map, c) != null) == water.Count;
        }

        public override void MapComponentUpdate()
        {
            Highlight.Update();
        }

        public override void ExposeData()
        {
            base.ExposeData();
            // Most maps have no marked water, so don't fill the save with an empty grid.
            BoolGrid saved = Any ? cells : null;
            Scribe_Deep.Look(ref saved, "NSH_noSwimCells");
            if (Scribe.mode == LoadSaveMode.LoadingVars && saved != null && saved.MapSizeMatches(map))
            {
                cells = saved;
            }
        }
    }
}
