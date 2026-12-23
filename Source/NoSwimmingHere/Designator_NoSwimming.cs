using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;

namespace NoSwimmingHere
{
    /// <summary>
    /// The tool in the Orders menu. Clicking water disallows swimming in the whole body of water,
    /// or allows it again if the clicked cell is already marked. Ctrl-clicking allows swimming only
    /// in that body, or everywhere again if it already is the only one. Patches/Orders_NoSwimming.xml
    /// adds the tool to the menu.
    /// </summary>
    public class Designator_NoSwimming : Designator
    {
        // The cursor text needs this many times a frame, and it means looking at the whole map.
        private (Map Map, IntVec3 Cell, bool SameTerrainOnly) onlyAllowedAskedFor;
        private bool onlyAllowedAnswer;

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

        // Holding Ctrl makes the click about all the other water on the map too.
        private static bool OnlyHere => Event.current.control;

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
            List<IntVec3> water = WaterFinder.BodyAt(Map, c, SameTerrainOnly);
            bool disallow;
            if (OnlyHere)
            {
                disallow = !noSwim.IsOnlyAllowed(water);
                if (disallow)
                {
                    noSwim.AllowOnly(water);
                }
                else
                {
                    noSwim.AllowEverywhere();
                }
            }
            else
            {
                disallow = !noSwim.IsDisallowed(c);
                noSwim.SetDisallowed(water, disallow);
            }
            onlyAllowedAskedFor = default;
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
            onlyAllowedAskedFor = default;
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
            if (OnlyHere && IsOnlyAllowedAt(c))
            {
                return "NSH_CursorAllowEverywhere".Translate();
            }
            string action = OnlyHere
                ? "NSH_CursorAllowOnlyHere".Translate()
                : (NoSwim.IsDisallowed(c) ? "NSH_CursorAllow" : "NSH_CursorDisallow").Translate();
            return SameTerrainOnly
                ? "NSH_CursorThisTerrainOnly".Translate(action, WaterFinder.WaterAt(Map, c).label).ToString()
                : action;
        }

        private bool IsOnlyAllowedAt(IntVec3 c)
        {
            var question = (Map, c, SameTerrainOnly);
            if (onlyAllowedAskedFor != question)
            {
                onlyAllowedAskedFor = question;
                onlyAllowedAnswer = NoSwim.IsOnlyAllowed(WaterFinder.BodyAt(Map, c, SameTerrainOnly));
            }
            return onlyAllowedAnswer;
        }

        private static void DrawCross(Rect iconRect)
        {
            GUI.DrawTexture(iconRect.ContractedBy(iconRect.width * 0.15f), NSH_Textures.Cross, ScaleMode.ScaleToFit);
        }
    }
}
