using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Verse;
using Verse.AI;

namespace NoSwimmingHere
{
    /// <summary>
    /// Odyssey's swimming recreation, minus the water where the player disallowed it.
    /// Patches/JoyGiver_GoSwimming.xml puts it in place of Odyssey's own class.
    ///
    /// Odyssey picks the closest region with water and plans one swim there. Rejecting that swim
    /// afterwards would stop colonists swimming at all whenever the closest water is disallowed,
    /// so this leaves disallowed water out of the search itself and moves on to the next region.
    /// On a map with no disallowed water, Odyssey's own code runs unchanged.
    /// </summary>
    public class JoyGiver_GoSwimmingWhereAllowed : JoyGiver_GoSwimming
    {
        // These match Odyssey's own search. The integration tests check that it hasn't changed.
        private const int MaxRegions = 100;
        private const float MinIndoorTemperature = 10f;
        private const float MaxVacuum = 0.5f;

        // A region at the edge of disallowed water can have good and bad places to start from.
        private const int TriesPerRegion = 3;

        public override Job TryGiveJob(Pawn pawn)
        {
            NoSwimMap noSwim = pawn.Map?.GetComponent<NoSwimMap>();
            if (noSwim == null || !noSwim.Any)
            {
                return base.TryGiveJob(pawn);
            }
            if (!ModLister.CheckOdyssey("Swimming") || PawnUtility.WillSoonHaveBasicNeed(pawn))
            {
                return null;
            }

            List<IntVec3> route = null;
            CellFinder.TryFindClosestRegionWith(
                pawn.GetRegion(),
                TraverseParms.For(pawn),
                region => IsPleasant(region, pawn) && TryFindRoute(region, pawn, noSwim, out route),
                MaxRegions,
                out _);
            return route == null ? null : MakeJob(route);
        }

        private static bool IsPleasant(Region region, Pawn pawn)
        {
            Room room = region.Room;
            bool enjoyable = room.PsychologicallyOutdoors
                ? HappyToSwimOutsideOnMap(pawn.Map)
                : room.Temperature > MinIndoorTemperature;
            return enjoyable
                && !region.IsForbiddenEntirely(pawn)
                && (!pawn.ConcernedByVacuum || room.Vacuum < MaxVacuum);
        }

        private static bool TryFindRoute(Region region, Pawn pawn, NoSwimMap noSwim, out List<IntVec3> route)
        {
            for (int i = 0; i < TriesPerRegion; i++)
            {
                if (!region.TryFindRandomCellInRegionUnforbidden(pawn, c => CanSwimAt(c, pawn, noSwim), out IntVec3 start))
                {
                    break;
                }
                // Odyssey's planner goes first, so other mods' changes to it still count. If it
                // finds a swim that strays into disallowed water, plan one that doesn't.
                if (SwimPathFinder.TryFindSwimPath(pawn, start, out route)
                    && (StaysInAllowedWater(route, noSwim) || TryPlanAround(start, pawn, noSwim, out route)))
                {
                    return true;
                }
            }
            route = null;
            return false;
        }

        private static bool CanSwimAt(IntVec3 c, Pawn pawn, NoSwimMap noSwim)
        {
            Map map = pawn.Map;
            if (!c.InBounds(map) || noSwim.IsDisallowed(c))
            {
                return false;
            }
            TerrainDef terrain = c.GetTerrain(map);
            return terrain.IsWater
                && terrain.toxicBuildupFactor == 0f
                && c.Standable(map)
                && !c.Fogged(map)
                && !PawnUtility.KnownDangerAt(c, map, pawn);
        }

        private static bool StaysInAllowedWater(List<IntVec3> route, NoSwimMap noSwim)
        {
            for (int i = 1; i < route.Count; i++)
            {
                if (GenSight.PointsOnLineOfSight(route[i - 1], route[i]).Any(noSwim.IsDisallowed))
                {
                    return false;
                }
            }
            return true;
        }

        private static bool TryPlanAround(IntVec3 start, Pawn pawn, NoSwimMap noSwim, out List<IntVec3> route)
        {
            route = SwimRoutePlanner.Plan(
                    (start.x, start.z),
                    c => CanSwimAt(ToCell(c), pawn, noSwim) && !ToCell(c).IsForbidden(pawn),
                    (from, to) => GenSight.LineOfSight(ToCell(from), ToCell(to), pawn.Map, false, c => !noSwim.IsDisallowed(c)),
                    () => Rand.Value)
                ?.Select(ToCell).ToList();
            return route != null;
        }

        private static IntVec3 ToCell((int X, int Z) c) => new(c.X, 0, c.Z);

        /// <summary>The same job Odyssey makes: swim to the first cell, then to each of the others.</summary>
        private Job MakeJob(List<IntVec3> route)
        {
            Job job = JobMaker.MakeJob(def.jobDef, route[0]);
            job.targetQueueA = route.Skip(1).Select(c => new LocalTargetInfo(c)).ToList();
            job.locomotionUrgency = LocomotionUrgency.Walk;
            return job;
        }
    }
}
