using System;
using System.Collections.Generic;

namespace EscapeFromDungeon.Generation
{
    /// <summary>
    /// Floors a depth zone covers. Floors count down toward the surface, so <see cref="From"/>
    /// is the deepest floor of the zone (where the players enter it) and <see cref="To"/> the shallowest.
    /// </summary>
    public readonly struct FloorRange
    {
        public readonly int From;
        public readonly int To;

        public FloorRange(int from, int to)
        {
            From = from;
            To = to;
        }

        public bool Contains(int floor) => floor <= From && floor >= To;

        /// <summary>0 on the first floor of the zone, 1 on its last one (closest to the surface).</summary>
        public float Progress(int floor)
        {
            if (From <= To) return 0f;
            float progress = (float)(From - floor) / (From - To);
            return Math.Min(1f, Math.Max(0f, progress));
        }

        public override string ToString() => $"{From}-{To}";
    }

    /// <summary>Finds which depth zone a floor belongs to and checks that the zones fit together.</summary>
    public sealed class DepthZoneTable
    {
        private readonly IReadOnlyList<FloorRange> _ranges;

        public DepthZoneTable(IReadOnlyList<FloorRange> ranges)
        {
            _ranges = ranges ?? throw new ArgumentNullException(nameof(ranges));
        }

        public int Count => _ranges.Count;

        /// <summary>Index of the first zone that covers the floor, or -1 if none does.</summary>
        public int IndexOf(int floor)
        {
            for (int i = 0; i < _ranges.Count; i++)
            {
                if (_ranges[i].Contains(floor)) return i;
            }

            return -1;
        }

        public float Progress(int zone, int floor) => _ranges[zone].Progress(floor);

        /// <summary>Grows a value from 0 at the start of a zone to <paramref name="atEnd"/> on its last floor.</summary>
        public static int Ramp(int atEnd, float progress) => (int)Math.Floor(atEnd * progress + 0.5f);

        /// <summary>
        /// Problems with the zones between the deepest and the shallowest floor:
        /// inverted ranges, floors no zone covers and floors more than one zone covers. Empty = all good.
        /// </summary>
        public List<string> Validate(int deepest, int shallowest)
        {
            var problems = new List<string>();

            for (int i = 0; i < _ranges.Count; i++)
            {
                if (_ranges[i].From < _ranges[i].To)
                {
                    problems.Add($"Zone {i} ({_ranges[i]}) is inverted: 'from' must be the deeper (higher) floor.");
                }
            }

            ReportRuns(problems, deepest, shallowest, count => count == 0, "No zone covers floors");
            ReportRuns(problems, deepest, shallowest, count => count > 1, "More than one zone covers floors");
            return problems;
        }

        private void ReportRuns(List<string> problems, int deepest, int shallowest, Func<int, bool> isProblem,
            string message)
        {
            int runStart = int.MinValue;

            for (int floor = deepest; floor >= shallowest - 1; floor--)
            {
                bool bad = floor >= shallowest && isProblem(Covering(floor));

                if (bad && runStart == int.MinValue)
                {
                    runStart = floor;
                }
                else if (!bad && runStart != int.MinValue)
                {
                    int runEnd = floor + 1;
                    problems.Add(runStart == runEnd ? $"{message} {runStart}." : $"{message} {runStart}-{runEnd}.");
                    runStart = int.MinValue;
                }
            }
        }

        private int Covering(int floor)
        {
            int count = 0;
            foreach (FloorRange range in _ranges)
            {
                if (range.Contains(floor)) count++;
            }

            return count;
        }
    }
}
