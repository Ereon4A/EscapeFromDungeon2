using System.Collections.Generic;

namespace EscapeFromDungeon.Players
{
    /// <summary>The players on the current floor, as seen by this machine.</summary>
    public sealed class PlayerRegistry
    {
        private readonly List<PlayerAvatar> _all = new List<PlayerAvatar>();

        public IReadOnlyList<PlayerAvatar> All => _all;

        /// <summary>The player controlled at this computer; null until they have spawned.</summary>
        public PlayerAvatar Local { get; private set; }

        public void Add(PlayerAvatar player)
        {
            _all.Add(player);
            if (player.IsOwner) Local = player;
        }

        public void Remove(PlayerAvatar player)
        {
            _all.Remove(player);
            if (Local == player) Local = null;
        }
    }
}
