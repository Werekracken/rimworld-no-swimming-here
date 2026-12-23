using System;
using System.Collections.Generic;
using System.Linq;
using Xunit;

namespace NoSwimmingHere.Tests
{
    /// <summary>
    /// Runs the route planner on small drawn maps: '~' is water, 'x' is water where swimming is
    /// disallowed, and '.' is land.
    /// </summary>
    public class SwimRoutePlannerTests
    {
        private const int Seeds = 200;

        private static readonly string[] OpenLake = Enumerable.Repeat(new string('~', 30), 30).ToArray();

        // The river mouth: allowed water on the left runs straight into disallowed water.
        private static readonly string[] HalfDisallowed = Enumerable.Repeat("~~~~~~xxxxxxxxxx", 16).ToArray();

        // An L of allowed water around disallowed water, so the straight way back is often blocked.
        private static readonly string[] Bend =
            Enumerable.Repeat("~~xxxxxxxxxxxxxxxx", 14).Concat(Enumerable.Repeat(new string('~', 18), 2)).ToArray();

        [Fact]
        public void A_swim_in_open_water_makes_every_stroke_and_comes_back_to_the_start()
        {
            foreach (var route in Routes(OpenLake, (15, 15)))
            {
                Assert.Equal(SwimRoutePlanner.Strokes + 2, route.Count);
                Assert.Equal((15, 15), route[0]);
                Assert.Equal((15, 15), route[^1]);
            }
        }

        [Fact]
        public void Strokes_are_longer_than_one_cell_and_no_longer_than_the_limit()
        {
            foreach (var route in Routes(OpenLake, (15, 15)))
            {
                for (int i = 1; i <= SwimRoutePlanner.Strokes; i++)
                {
                    double length = Math.Sqrt(Math.Pow(route[i].X - route[i - 1].X, 2) + Math.Pow(route[i].Z - route[i - 1].Z, 2));
                    Assert.InRange(length, 1.01, SwimRoutePlanner.MaxStroke);
                }
            }
        }

        public static TheoryData<string> MapsWithDisallowedWater() => new() { nameof(HalfDisallowed), nameof(Bend) };

        [Theory]
        [MemberData(nameof(MapsWithDisallowedWater))]
        public void A_swim_never_enters_disallowed_water_even_on_the_way_back(string mapName)
        {
            string[] map = mapName == nameof(Bend) ? Bend : HalfDisallowed;
            foreach (var start in AllowedCells(map))
            {
                foreach (var route in Routes(map, start, seeds: 5))
                {
                    Assert.All(route, cell => Assert.Equal('~', At(map, cell)));
                    for (int i = 1; i < route.Count; i++)
                    {
                        Assert.All(Line(route[i - 1], route[i]), cell => Assert.Equal('~', At(map, cell)));
                    }
                }
            }
        }

        [Fact]
        public void A_swim_beside_disallowed_water_always_finds_a_way()
        {
            foreach (var start in AllowedCells(HalfDisallowed))
            {
                Assert.All(Enumerable.Range(0, 5), seed => Assert.NotNull(Plan(HalfDisallowed, start, seed)));
            }
        }

        [Fact]
        public void A_dead_end_is_swum_back_out_of()
        {
            string[] channel = { "~~~~~~~~" };
            Assert.All(Enumerable.Range(0, Seeds), seed => Assert.NotNull(Plan(channel, (7, 0), seed)));
        }

        [Theory]
        [InlineData("~")] // nowhere to go
        [InlineData("~~")] // the only other cell is too close to be a stroke
        [InlineData("~xxxxx~")] // the allowed water across the marked part is out of reach
        public void Water_too_small_to_swim_in_gives_no_route(string row)
        {
            Assert.Null(Plan(new[] { row }, (0, 0), seed: 1));
        }

        [Fact]
        public void Swims_vary()
        {
            Assert.True(Routes(OpenLake, (15, 15)).Select(route => string.Join(" ", route)).Distinct().Count() > Seeds / 2);
        }

        [Fact]
        public void Swims_keep_heading_onwards_instead_of_doubling_back_in_open_water()
        {
            // Without the penalty for sharp turns, the swimmer would jitter around the start.
            double farthest = Routes(OpenLake, (15, 15)).Average(route => route.Max(c => Math.Max(Math.Abs(c.X - 15), Math.Abs(c.Z - 15))));
            Assert.True(farthest > 6, $"The average swim only got {farthest:0.0} cells away.");
        }

        private static IEnumerable<List<(int X, int Z)>> Routes(string[] map, (int X, int Z) start, int seeds = Seeds)
        {
            return Enumerable.Range(0, seeds).Select(seed => Plan(map, start, seed)).Where(route => route != null);
        }

        private static List<(int X, int Z)> Plan(string[] map, (int X, int Z) start, int seed)
        {
            var random = new Random(seed);
            return SwimRoutePlanner.Plan(
                start,
                cell => At(map, cell) == '~',
                (from, to) => Line(from, to).All(cell => At(map, cell) == '~'),
                random.NextSingle);
        }

        private static char At(string[] map, (int X, int Z) cell)
        {
            return cell.Z >= 0 && cell.Z < map.Length && cell.X >= 0 && cell.X < map[cell.Z].Length ? map[cell.Z][cell.X] : '.';
        }

        private static IEnumerable<(int X, int Z)> AllowedCells(string[] map)
        {
            return from z in Enumerable.Range(0, map.Length)
                   from x in Enumerable.Range(0, map[z].Length)
                   where map[z][x] == '~'
                   select (x, z);
        }

        /// <summary>The cells on a straight line, including both ends.</summary>
        private static IEnumerable<(int X, int Z)> Line((int X, int Z) from, (int X, int Z) to)
        {
            int steps = Math.Max(1, 4 * Math.Max(Math.Abs(to.X - from.X), Math.Abs(to.Z - from.Z)));
            return Enumerable.Range(0, steps + 1)
                .Select(i => (
                    (int)Math.Round(from.X + ((to.X - from.X) * i / (double)steps)),
                    (int)Math.Round(from.Z + ((to.Z - from.Z) * i / (double)steps))))
                .Distinct();
        }
    }
}
