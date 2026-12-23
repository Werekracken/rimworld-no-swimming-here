using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;

namespace NoSwimmingHere
{
    /// <summary>
    /// The tool in the Orders menu. Clicking water disallows swimming in the whole body of water,
    /// or allows it again if the clicked cell is already marked. Patches/Orders_NoSwimming.xml
    /// adds it to the menu.
    /// </summary>
    public class Designator_NoSwimming : Designator
    {
        public Designator_NoSwimming()
        {
            defaultLabel = "NSH_ToolLabel".Translate();
            defaultDesc = "NSH_ToolDesc".Translate();
            icon = NSH_Textures.ToolIcon;
            useMouseIcon = true;
        }

        private NoSwimMap NoSwim => Map.GetComponent<NoSwimMap>();

        // Holding Shift narrows the click to connected water of the clicked terrain.
        private static bool SameTerrainOnly => Event.current.shift;

        public override AcceptanceReport CanDesignateCell(IntVec3 loc)
        {
            // Fog gets the same answer as dry land, so the tool can't be used to find hidden water.
            if (!loc.InBounds(Map) || loc.Fogged(Map) || WaterFinder.WaterAt(Map, loc) == null)
            {
                return "NSH_MustClickWater".Translate();
            }
            return true;
        }

        public override void DesignateSingleCell(IntVec3 c)
        {
            NoSwimMap noSwim = NoSwim;
            bool disallow = !noSwim.IsDisallowed(c);
            List<IntVec3> water = WaterFinder.BodyAt(Map, c, SameTerrainOnly);
            noSwim.SetDisallowed(water, disallow);
            if (disallow)
            {
                Swimmers.StopWhereDisallowed(noSwim);
            }
            soundSucceeded = disallow ? SoundDefOf.Designate_ZoneAdd : SoundDefOf.Designate_ZoneDelete;
        }

        public override void Selected()
        {
            // Water may have flooded, dried up, or been discovered since the tool was last used.
            NoSwim.Highlight.Refresh();
        }

        public override void SelectedUpdate()
        {
            GenUI.RenderMouseoverBracket();
            NoSwim.Highlight.Show();
        }

        public override void DrawIcon(Rect rect, Material buttonMat, GizmoRenderParms parms)
        {
            base.DrawIcon(rect, buttonMat, parms);
            GUI.color = parms.lowLight ? Color.white.ToTransparent(0.6f) : Color.white;
            DrawCross(rect);
            GUI.color = Color.white;
        }

        /// <summary>The icon beside the cursor, and what a click here would do.</summary>
        public override void DrawMouseAttachments()
        {
            GenUI.DrawMouseAttachment(icon, CursorText(), postDrawAction: DrawCross);
        }

        private string CursorText()
        {
            IntVec3 c = UI.MouseCell();
            if (!CanDesignateCell(c).Accepted)
            {
                return "";
            }
            string action = (NoSwim.IsDisallowed(c) ? "NSH_CursorAllow" : "NSH_CursorDisallow").Translate();
            return SameTerrainOnly
                ? "NSH_CursorThisTerrainOnly".Translate(action, WaterFinder.WaterAt(Map, c).label).ToString()
                : action;
        }

        private static void DrawCross(Rect iconRect)
        {
            GUI.DrawTexture(iconRect.ContractedBy(iconRect.width * 0.15f), NSH_Textures.Cross, ScaleMode.ScaleToFit);
        }
    }
}
