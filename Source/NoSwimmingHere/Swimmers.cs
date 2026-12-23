using System.Linq;
using RimWorld;
using Verse;
using Verse.AI;

namespace NoSwimmingHere
{
    /// <summary>Handles pawns who are already swimming when the player disallows it.</summary>
    public static class Swimmers
    {
        /// <summary>
        /// Ends the swim of every pawn who is swimming in, or still heading for, disallowed water.
        /// They pick something else to do straight away, and keep the recreation gained so far.
        /// </summary>
        public static void StopWhereDisallowed(NoSwimMap noSwim)
        {
            // A copy, because ending a job starts another, which could change the list.
            foreach (Pawn pawn in noSwim.map.mapPawns.AllPawnsSpawned.ToList())
            {
                if (pawn.jobs?.curDriver is JobDriver_GoSwimming && WillSwimWhereDisallowed(pawn, noSwim))
                {
                    pawn.jobs.EndCurrentJob(JobCondition.InterruptForced);
                }
            }
        }

        private static bool WillSwimWhereDisallowed(Pawn pawn, NoSwimMap noSwim)
        {
            Job job = pawn.CurJob;
            return (job.swimming && noSwim.IsDisallowed(pawn.Position))
                || IsDisallowed(job.targetA, noSwim)
                || (job.targetQueueA != null && job.targetQueueA.Any(target => IsDisallowed(target, noSwim)));
        }

        private static bool IsDisallowed(LocalTargetInfo target, NoSwimMap noSwim)
        {
            return target.IsValid && target.Cell.InBounds(noSwim.map) && noSwim.IsDisallowed(target.Cell);
        }
    }
}
