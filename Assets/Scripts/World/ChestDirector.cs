using System;
using EscapeFromDungeon.Run;
using UnityEngine;

namespace EscapeFromDungeon.World
{
    /// <summary>
    /// Decides whether a chest opens and what is in it. Used only on the host;
    /// FloorSync tells the clients which chests are open.
    /// </summary>
    public sealed class ChestDirector
    {
        // Wider than the chest trigger: the host sees a running player slightly behind where they really are
        private const float MaxReach = 4f;

        private readonly LevelBuilder _level;
        private readonly System.Random _random = new System.Random();

        /// <summary>Raised when a chest opens, with its index.</summary>
        public event Action<int> Opened;

        public ChestDirector(LevelBuilder level)
        {
            _level = level;
        }

        /// <summary>
        /// Opens a chest for a player standing at <paramref name="position"/>. False if the chest is
        /// already open (someone was faster) or out of reach.
        /// </summary>
        public bool TryOpen(int chest, Vector3 position, bool hasMap, out ItemKind loot)
        {
            loot = default;
            if (chest < 0 || chest >= _level.Chests.Count) return false;

            ChestInteract target = _level.Chests[chest];
            if (target.IsOpen) return false;

            float distance = Vector3.Distance(target.transform.position, position);
            if (distance > MaxReach)
            {
                Debug.LogWarning($"Chest {chest} was not opened: the player is {distance:F1} m away.", target);
                return false;
            }

            loot = ChestLoot.Roll(_random, hasMap);
            target.Open();
            Opened?.Invoke(chest);
            return true;
        }
    }
}
