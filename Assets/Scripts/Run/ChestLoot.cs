using System;

namespace EscapeFromDungeon.Run
{
    /// <summary>What a chest gives to the player who opens it.</summary>
    public static class ChestLoot
    {
        private const int MapChance = 30; // percent
        private const int BatteryChance = 40; // the rest is adrenaline

        /// <summary>A player who already has the map gets adrenaline instead of a second one.</summary>
        public static ItemKind Roll(Random random, bool hasMap)
        {
            int roll = random.Next(100);
            if (roll < MapChance) return hasMap ? ItemKind.Adrenaline : ItemKind.Map;
            return roll < MapChance + BatteryChance ? ItemKind.Battery : ItemKind.Adrenaline;
        }
    }
}
