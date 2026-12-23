using System;
using System.Collections.Generic;

namespace NoSwimmingHere
{
    /// <summary>
    /// Plans a swim that never enters water where swimming is disallowed. The game's own planner
    /// doesn't know about disallowed water, so this one takes over near its edge.
    ///
    /// Pure logic, with no RimWorld code, so the unit tests can run it on small drawn maps.
    /// Cells are (X, Z), as in the game.
    /// </summary>
    public static class SwimRoutePlanner
    {
        /// <summary>How many times the swimmer heads for a new spot before turning back.</summary>
        public const int Strokes = 12;

        /// <summary>The longest single stroke, in cells.</summary>
        public const int MaxStroke = 3;

        // The swimmer starts to prefer turning back this far from the start, and never goes past the limit.
        private const float ComfortableDistance = 40f;
        private const float DistanceLimit = 60f;

        // Turning back sharply is a last resort: it's only for dead ends.
        private const float SharpTurnCosine = -0.34f;
        private const float SharpTurnFactor = 0.01f;

        private static readonly (int X, int Z)[] StrokeOffsets = MakeStrokeOffsets();

        /// <summary>
        /// The cells to swim to in order, starting at <paramref name="start"/> and ending back
        /// there. Null if the swimmer gets stuck, such as in a pool that's too small.
        /// </summary>
        /// <param name="start">Where the swim starts. The caller has checked that it's allowed.</param>
        /// <param name="canSwimAt">Whether the swimmer may head for a cell.</param>
        /// <param name="canSwimBetween">Whether the straight line between two cells is clear and allowed.</param>
        /// <param name="random">Random numbers from 0 to 1, so that swims vary.</param>
        public static List<(int X, int Z)> Plan(
            (int X, int Z) start,
            Func<(int X, int Z), bool> canSwimAt,
            Func<(int X, int Z), (int X, int Z), bool> canSwimBetween,
            Func<float> random)
        {
            var route = new List<(int X, int Z)> { start };
            for (int stroke = 0; stroke < Strokes; stroke++)
            {
                var from = route[route.Count - 1];
                var best = from;
                float bestScore = 0f;
                foreach (var offset in StrokeOffsets)
                {
                    var to = (X: from.X + offset.X, Z: from.Z + offset.Z);
                    float score = Score(route, offset, to) * (0.5f + (0.5f * random()));
                    // Score first: it's much cheaper than looking at the map.
                    if (score > bestScore && canSwimAt(to) && canSwimBetween(from, to))
                    {
                        best = to;
                        bestScore = score;
                    }
                }
                if (bestScore <= 0f)
                {
                    return null;
                }
                route.Add(best);
            }
            AddWayBack(route, canSwimBetween);
            return route;
        }

        private static float Score(List<(int X, int Z)> route, (int X, int Z) offset, (int X, int Z) to)
        {
            float distance = Length(to.X - route[0].X, to.Z - route[0].Z);
            float score = Math.Clamp((DistanceLimit - distance) / (DistanceLimit - ComfortableDistance), 0f, 1f);
            if (route.Count >= 2)
            {
                var last = route[route.Count - 1];
                var previous = route[route.Count - 2];
                int dx = last.X - previous.X;
                int dz = last.Z - previous.Z;
                float cosine = ((dx * offset.X) + (dz * offset.Z)) / (Length(dx, dz) * Length(offset.X, offset.Z));
                if (cosine < SharpTurnCosine)
                {
                    score *= SharpTurnFactor;
                }
            }
            return score;
        }

        /// <summary>Straight back if that stays in allowed water. Otherwise, back the way they came.</summary>
        private static void AddWayBack(List<(int X, int Z)> route, Func<(int X, int Z), (int X, int Z), bool> canSwimBetween)
        {
            if (canSwimBetween(route[route.Count - 1], route[0]))
            {
                route.Add(route[0]);
                return;
            }
            for (int i = route.Count - 2; i >= 0; i--)
            {
                route.Add(route[i]);
            }
        }

        /// <summary>Every step longer than one cell, up to the longest stroke.</summary>
        private static (int X, int Z)[] MakeStrokeOffsets()
        {
            var offsets = new List<(int X, int Z)>();
            for (int x = -MaxStroke; x <= MaxStroke; x++)
            {
                for (int z = -MaxStroke; z <= MaxStroke; z++)
                {
                    int squared = (x * x) + (z * z);
                    if (squared > 1 && squared <= MaxStroke * MaxStroke)
                    {
                        offsets.Add((x, z));
                    }
                }
            }
            return offsets.ToArray();
        }

        private static float Length(int x, int z) => MathF.Sqrt((x * x) + (z * z));
    }
}
