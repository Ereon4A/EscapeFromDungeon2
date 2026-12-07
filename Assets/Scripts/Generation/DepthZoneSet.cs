using System.Collections.Generic;
using EscapeFromDungeon.Run;
using UnityEngine;

namespace EscapeFromDungeon.Generation
{
    /// <summary>All depth zones of a run, from the bottom of the dungeon to the surface.</summary>
    [CreateAssetMenu(fileName = "DepthZoneSet", menuName = "Escape From Dungeon/Depth Zone Set")]
    public class DepthZoneSet : ScriptableObject
    {
        [SerializeField] private DepthZone[] _zones = new DepthZone[0];

        /// <summary>The zone the floor belongs to, or null if none covers it.</summary>
        public DepthZone Find(int floor, out float progress)
        {
            List<DepthZone> zones = Zones();
            int index = Table(zones).IndexOf(floor);

            progress = index < 0 ? 0f : zones[index].Floors.Progress(floor);
            return index < 0 ? null : zones[index];
        }

        private void OnValidate()
        {
            List<DepthZone> zones = Zones();
            if (zones.Count == 0) return;

            foreach (string problem in Table(zones).Validate(RunState.StartingFloor, 1))
            {
                Debug.LogWarning($"Depth zone set '{name}': {problem}", this);
            }
        }

        private List<DepthZone> Zones()
        {
            var zones = new List<DepthZone>(_zones.Length);
            foreach (DepthZone zone in _zones)
            {
                if (zone != null) zones.Add(zone);
            }

            return zones;
        }

        private static DepthZoneTable Table(List<DepthZone> zones)
        {
            var ranges = new List<FloorRange>(zones.Count);
            foreach (DepthZone zone in zones) ranges.Add(zone.Floors);
            return new DepthZoneTable(ranges);
        }
    }
}
