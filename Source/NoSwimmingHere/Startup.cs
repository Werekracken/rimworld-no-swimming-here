using RimWorld;
using UnityEngine;
using Verse;

namespace NoSwimmingHere
{
    /// <summary>RimWorld's own pictures. They're loaded from the game, not copied into this mod.</summary>
    [StaticConstructorOnStartup]
    public static class NSH_Textures
    {
        // A swimming duck with RimWorld's "forbidden" cross drawn over it.
        public static readonly Texture2D ToolIcon = ContentFinder<Texture2D>.Get("Things/Pawn/Animal/Duck/SwimmingDuckMale_east");
        public static readonly Texture2D Cross = ContentFinder<Texture2D>.Get("Things/Special/ForbiddenOverlay");
    }

    /// <summary>
    /// The mod relies on Patches/JoyGiver_GoSwimming.xml. If another mod loaded later swaps in its
    /// own class, say so, instead of colonists silently swimming where they shouldn't.
    /// </summary>
    [StaticConstructorOnStartup]
    public static class SwimmingCheck
    {
        static SwimmingCheck()
        {
            JoyGiverDef swimming = DefDatabase<JoyGiverDef>.GetNamedSilentFail("GoSwimming");
            if (swimming != null && !typeof(JoyGiver_GoSwimmingWhereAllowed).IsAssignableFrom(swimming.giverClass))
            {
                Log.Warning($"[No Swimming Here] Another mod replaced the swimming recreation with {swimming.giverClass?.FullName}. "
                    + "Colonists may swim where you disallowed it. Loading No Swimming Here after that mod should fix it.");
            }
        }
    }
}
