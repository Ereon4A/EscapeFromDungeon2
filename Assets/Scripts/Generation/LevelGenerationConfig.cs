using System.Collections.Generic;
using UnityEngine;

namespace EscapeFromDungeon.Generation
{
    /// <summary>Tunable generation settings of a floor, stored as an asset.</summary>
    [CreateAssetMenu(fileName = "LevelGenerationConfig", menuName = "Escape From Dungeon/Level Generation Config")]
    public class LevelGenerationConfig : ScriptableObject
    {
        [Tooltip("Needs at least one Start, one Exit and one Room or Corridor template. An optional Heart becomes the center.")]
        [SerializeField] private RoomTemplateAsset[] _templates = new RoomTemplateAsset[0];

        [Header("Size (modules per floor, start, exit and corridors included)")]
        [SerializeField, Min(2)] private int _minRooms = 12;
        [SerializeField, Min(2)] private int _maxRooms = 20;

        [Header("Content")]
        [SerializeField, Min(0)] private int _chestCount = 4;
        [SerializeField, Min(0)] private int _enemyCount = 1;

        [Tooltip("Enemies only spawn in rooms at least this many steps away from the start room.")]
        [SerializeField, Min(0)] private int _minEnemyDistanceFromStart = 2;

        [Header("Shape")]
        [Tooltip("Extra connections that turn dead ends into circuits.")]
        [SerializeField, Min(0)] private int _loopCount = 4;

        [Tooltip("A loop only joins rooms at least this many steps apart.")]
        [SerializeField, Min(1)] private int _minLoopDistance = 4;

        [Tooltip("Longest corridor a loop may dig, in cells.")]
        [SerializeField, Min(1)] private int _maxLoopCorridorLength = 20;

        [Tooltip("At most this many corridor modules in a row. 0 = no limit.")]
        [SerializeField, Min(0)] private int _maxCorridorChain = 2;

        [Tooltip("0 = grow anywhere; higher = rounder, denser floors around the heart.")]
        [SerializeField, Range(0, 6)] private int _compactness = 2;

        [Header("Generation")]
        [Tooltip("How many layouts to try before giving up.")]
        [SerializeField, Min(1)] private int _maxAttempts = 20;

        public GenerationSettings ToSettings()
        {
            var templates = new List<RoomTemplate>(_templates.Length);
            foreach (RoomTemplateAsset asset in _templates)
            {
                if (asset != null) templates.Add(asset.ToTemplate());
            }

            return new GenerationSettings
            {
                Templates = templates,
                MinRooms = _minRooms,
                MaxRooms = Mathf.Max(_minRooms, _maxRooms),
                ChestCount = _chestCount,
                EnemyCount = _enemyCount,
                MinEnemyDistanceFromStart = _minEnemyDistanceFromStart,
                LoopCount = _loopCount,
                MinLoopDistance = _minLoopDistance,
                MaxLoopCorridorLength = _maxLoopCorridorLength,
                MaxCorridorChain = _maxCorridorChain,
                Compactness = _compactness,
                MaxAttempts = _maxAttempts
            };
        }
    }
}
