using System;
using UnityEngine;

namespace EscapeFromDungeon.Generation
{
    /// <summary>
    /// One room template stored as an asset, so rooms can be added and tuned without code.
    /// The layout uses the RoomTemplateParser legend; the asset name becomes the template name.
    /// </summary>
    [CreateAssetMenu(fileName = "Room", menuName = "Escape From Dungeon/Room Template")]
    public class RoomTemplateAsset : ScriptableObject
    {
        [SerializeField] private RoomKind _kind = RoomKind.Room;

        [Tooltip("Relative chance to be picked among templates of the same kind.")]
        [SerializeField, Min(0.01f)] private float _weight = 1f;

        [Tooltip("How many times this room may appear on one floor. 0 = unlimited.")]
        [SerializeField, Min(0)] private int _maxPerFloor;

        [Tooltip("# wall, . floor, D doorway, space empty. Markers on floor: P start, X exit, C chest, E enemy, o decor, T tree (Heart only). The first line is north.")]
        [SerializeField, TextArea(7, 30)] private string _layout = "";

        public RoomKind Kind => _kind;

        public RoomTemplate ToTemplate() => RoomTemplateParser.Parse(name, _kind, _layout, _weight, _maxPerFloor);

        private void OnValidate()
        {
            if (string.IsNullOrWhiteSpace(_layout)) return;

            try
            {
                ToTemplate();
            }
            catch (Exception e) when (e is FormatException || e is ArgumentException)
            {
                Debug.LogError($"Room template '{name}' is invalid: {e.Message}", this);
            }
        }
    }
}
