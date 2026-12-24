using System;
using EscapeFromDungeon.Run;
using Unity.Netcode;

namespace EscapeFromDungeon.Players
{
    /// <summary>What a player carries, in the form it is sent from the host to that player.</summary>
    public struct ItemsSnapshot : INetworkSerializeByMemcpy, IEquatable<ItemsSnapshot>
    {
        public int Batteries;
        public int Adrenaline;
        public bool HasMap;

        public ItemsSnapshot(PlayerItems items)
        {
            Batteries = items.Batteries;
            Adrenaline = items.Adrenaline;
            HasMap = items.HasMap;
        }

        public bool Equals(ItemsSnapshot other) =>
            Batteries == other.Batteries && Adrenaline == other.Adrenaline && HasMap == other.HasMap;

        public override bool Equals(object obj) => obj is ItemsSnapshot other && Equals(other);

        public override int GetHashCode() => HashCode.Combine(Batteries, Adrenaline, HasMap);
    }
}
