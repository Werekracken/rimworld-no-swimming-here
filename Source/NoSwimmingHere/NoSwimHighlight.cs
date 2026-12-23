using UnityEngine;
using Verse;

namespace NoSwimmingHere
{
    /// <summary>
    /// Tints water while the tool is in use: red where swimming is disallowed, and blue where it's
    /// allowed. That includes deep water, so that every click shows. Nobody can swim there unless
    /// another mod makes it passable. Red and blue stay distinct with red-green color blindness,
    /// and the blue is strong enough to show up on water.
    /// </summary>
    public class NoSwimHighlight : ICellBoolGiver
    {
        private static readonly Color Disallowed = new(1f, 0.25f, 0.2f);
        private static readonly Color Allowed = new(0.05f, 0.3f, 1f);
        private const float Opacity = 0.55f;

        private readonly NoSwimMap noSwim;
        private CellBoolDrawer drawer;

        public NoSwimHighlight(NoSwimMap noSwim)
        {
            this.noSwim = noSwim;
        }

        // Each cell has its own color, which the game multiplies by this one.
        public Color Color => Color.white;

        /// <summary>Leaves out marked cells that are dry right now, and water the player hasn't discovered.</summary>
        public bool GetCellBool(int index)
        {
            Map map = noSwim.map;
            IntVec3 c = map.cellIndices.IndexToCell(index);
            return !c.Fogged(map) && WaterFinder.WaterAt(map, c) != null;
        }

        public Color GetCellExtraColor(int index)
        {
            return noSwim.IsDisallowed(noSwim.map.cellIndices.IndexToCell(index)) ? Disallowed : Allowed;
        }

        /// <summary>Shows the highlight this frame.</summary>
        public void Show()
        {
            drawer ??= new CellBoolDrawer(this, noSwim.map.Size.x, noSwim.map.Size.z, Opacity);
            drawer.MarkForDraw();
        }

        /// <summary>Works out again which cells to tint, the next time it's shown.</summary>
        public void Refresh() => drawer?.SetDirty();

        public void Update() => drawer?.CellBoolDrawerUpdate();
    }
}
