using System;
using System.Collections.Generic;
using EscapeFromDungeon.Generation;
using EscapeFromDungeon.Networking;
using UnityEngine;
using VContainer.Unity;

namespace EscapeFromDungeon.World
{
    /// <summary>
    /// Decides when the maze shifts. Every so often it warns, waits a few seconds, then opens one
    /// gate and closes another, skipping gates someone is standing in.
    /// Plain C# ticked by VContainer. Runs only on the host; FloorSync sends the changes to the clients.
    /// </summary>
    public sealed class MazeShiftDirector : ITickable
    {
        private readonly LevelBuilder _level;
        private readonly NetworkSession _session;

        private System.Random _timing;
        private float _untilShift = -1f;
        private bool _warned;
        private int _shiftIndex;

        /// <summary>Raised once before each shift with the seconds left; hook rumble, sound and camera shake here.</summary>
        public event Action<float> ShiftWarning;

        /// <summary>Raised when gates start moving, with what changed.</summary>
        public event Action<IReadOnlyList<GateChange>> Shifted;

        public MazeShiftDirector(LevelBuilder level, NetworkSession session)
        {
            _level = level;
            _session = session;
        }

        public void Tick()
        {
            if (_session.IsRemoteClient) return;

            MazeGates gates = _level.Gates;
            if (gates == null || gates.Gates.Count == 0) return;

            ShiftTiming timing = _level.ShiftTiming;
            if (_timing == null)
            {
                _timing = new System.Random(unchecked(_level.Seed * 92821 + 3));
                _untilShift = NextInterval(timing);
            }

            _untilShift -= Time.deltaTime; // 0 while paused, so the maze waits too

            if (!_warned && _untilShift <= timing.WarningSeconds)
            {
                _warned = true;
                ShiftWarning?.Invoke(Mathf.Max(0f, _untilShift));
            }

            if (_untilShift > 0f) return;

            IReadOnlyList<GateChange> changes = gates.PlanShift(_shiftIndex, gate => !_level.GateView(gate).IsOccupied());
            _level.ShiftGates(changes);

            _shiftIndex++;
            _warned = false;
            _untilShift = NextInterval(timing);
            Shifted?.Invoke(changes);
        }

        private float NextInterval(ShiftTiming timing)
        {
            float min = Mathf.Max(timing.WarningSeconds + 1f, timing.MinInterval);
            float max = Mathf.Max(min, timing.MaxInterval);
            return min + (float)_timing.NextDouble() * (max - min);
        }
    }

    /// <summary>How often the maze shifts, in seconds.</summary>
    [Serializable]
    public struct ShiftTiming
    {
        public float MinInterval;
        public float MaxInterval;
        public float WarningSeconds;

        public ShiftTiming(float minInterval, float maxInterval, float warningSeconds)
        {
            MinInterval = minInterval;
            MaxInterval = maxInterval;
            WarningSeconds = warningSeconds;
        }
    }
}
