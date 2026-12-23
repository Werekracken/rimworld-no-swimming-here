using LudeonTK;
using RimWorld;
using Verse;
using Verse.AI;
using Verse.Sound;

namespace NoSwimmingHere
{
    /// <summary>
    /// A development mode action for testing where colonists swim. Its text isn't translated, the
    /// same as RimWorld's own debug actions.
    /// </summary>
    public static class DebugActions_Swimming
    {
        // Both the start and the route are random, so one failure doesn't mean there's nowhere to swim.
        private const int Tries = 10;

        // Low enough that the swim doesn't end early because the pawn has had enough recreation.
        private const float RecreationBeforeSwim = 0.3f;

        /// <summary>
        /// Sends a pawn swimming wherever they'd choose to go themselves. It first deals with the
        /// reasons a pawn would refuse (hungry, tired, enough recreation, schedule), which makes
        /// RimWorld's own "Try joy giver" fail without saying why.
        /// </summary>
        [DebugAction("No Swimming Here", "Swim now", requiresOdyssey: true, actionType = DebugActionType.ToolMapForPawns, allowedGameStates = AllowedGameStates.PlayingOnMap)]
        public static void SwimNow(Pawn pawn)
        {
            if (pawn.needs?.joy == null || pawn.Downed)
            {
                Reject($"{pawn.LabelShort} can't swim: they're downed, or have no need for recreation.");
                return;
            }
            if (pawn.needs.food != null)
            {
                pawn.needs.food.CurLevelPercentage = 1f;
            }
            if (pawn.needs.rest != null)
            {
                pawn.needs.rest.CurLevelPercentage = 1f;
            }
            pawn.needs.joy.CurLevelPercentage = RecreationBeforeSwim;

            Job job = FindSwim(pawn);
            if (job == null)
            {
                Reject($"{pawn.LabelShort} can't swim: {WhyNot(pawn.Map)}");
                return;
            }
            if (pawn.Drafted)
            {
                pawn.drafter.Drafted = false;
            }
            job.ignoreJoyTimeAssignment = true;
            pawn.jobs.StartJob(job, JobCondition.InterruptForced);
            SoundDefOf.ColonistOrdered.PlayOneShotOnCamera();
        }

        private static Job FindSwim(Pawn pawn)
        {
            JoyGiver swimming = DefDatabase<JoyGiverDef>.GetNamed("GoSwimming").Worker;
            Job job = null;
            for (int i = 0; i < Tries && job == null; i++)
            {
                job = swimming.TryGiveJob(pawn);
            }
            return job;
        }

        private static string WhyNot(Map map)
        {
            return JoyGiver_GoSwimming.HappyToSwimOutsideOnMap(map)
                ? "no allowed water that's big enough, close enough, and in their allowed area."
                : $"it's too cold outside ({map.mapTemperature.OutdoorTemp.ToStringTemperature()}, and they want {10f.ToStringTemperature()}), "
                    + "or something like toxic fallout is keeping them in. No water indoors would do either.";
        }

        private static void Reject(string message) => Messages.Message(message, MessageTypeDefOf.RejectInput, historical: false);
    }
}
