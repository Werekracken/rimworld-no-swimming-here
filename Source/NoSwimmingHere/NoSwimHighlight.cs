using UnityEngine;
using Verse;

namespace NoSwimmingHere
{
    /// <summary>Tints the water where swimming is disallowed, while the tool is in use.</summary>
    public class NoSwimHighlight : ICellBoolGiver
    {
        private static readonly Color Tint = new(1f, 0.25f, 0.2f);
        private const float Opacity = 0.45f;

        private readonly NoSwimMap noSwim;
        private CellBoolDrawer drawer;

        public NoSwimHighlight(NoSwimMap noSwim)
        {
            this.noSwim = noSwim;
        }

        public Color Color => Tint;

        /// <summary>Leaves out marked cells that are dry right now, and ones the player hasn't discovered.</summary>
        public bool GetCellBool(int index)
        {
            Map map = noSwim.map;
            IntVec3 c = map.cellIndices.IndexToCell(index);
            return noSwim.IsDisallowed(c) && !c.Fogged(map) && WaterFinder.WaterAt(map, c) != null;
        }

        public Color GetCellExtraColor(int index) => Color.white;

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
