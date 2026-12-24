using System;

namespace EscapeFromDungeon.Run
{
    public enum ItemKind : byte
    {
        Battery,
        Adrenaline,
        Map
    }

    /// <summary>What one player carries. The host keeps one of these for every player.</summary>
    public sealed class PlayerItems
    {
        public int Batteries { get; private set; }
        public int Adrenaline { get; private set; }

        /// <summary>The map of the current floor; it is useless on any other.</summary>
        public bool HasMap { get; private set; }

        public PlayerItems()
        {
        }

        public PlayerItems(int batteries, int adrenaline, bool hasMap)
        {
            if (batteries < 0) throw new ArgumentOutOfRangeException(nameof(batteries));
            if (adrenaline < 0) throw new ArgumentOutOfRangeException(nameof(adrenaline));

            Batteries = batteries;
            Adrenaline = adrenaline;
            HasMap = hasMap;
        }

        public void Add(ItemKind item)
        {
            switch (item)
            {
                case ItemKind.Battery: Batteries++; break;
                case ItemKind.Adrenaline: Adrenaline++; break;
                case ItemKind.Map: HasMap = true; break;
                default: throw new ArgumentOutOfRangeException(nameof(item), item, null);
            }
        }

        /// <summary>Takes one item away. False if there is none, or if it is not used up (the map).</summary>
        public bool TryUse(ItemKind item)
        {
            switch (item)
            {
                case ItemKind.Battery when Batteries > 0: Batteries--; return true;
                case ItemKind.Adrenaline when Adrenaline > 0: Adrenaline--; return true;
                default: return false;
            }
        }

        public void DropMap() => HasMap = false;
    }
}
