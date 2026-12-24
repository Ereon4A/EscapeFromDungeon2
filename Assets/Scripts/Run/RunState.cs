using System.Collections.Generic;

namespace EscapeFromDungeon.Run
{
    /// <summary>
    /// State of the current run: which floor the players are on and what each of them carries.
    /// Lives in the project scope so it survives scene reloads between floors.
    /// Items are only kept on the host; a client is told about its own through its player object.
    /// </summary>
    public sealed class RunState
    {
        public const int StartingFloor = 100;

        /// <summary>The network id of the host, who is also the only player whose items are saved.</summary>
        public const ulong HostId = 0;

        private readonly Dictionary<ulong, PlayerItems> _items = new Dictionary<ulong, PlayerItems>();

        /// <summary>Seed chosen when the run starts. Every floor layout is derived from it.</summary>
        public int RunSeed { get; private set; }

        public int CurrentFloor { get; private set; } = StartingFloor;

        public PlayerItems HostItems => ItemsOf(HostId);

        /// <summary>Seed for generating the current floor.</summary>
        public int FloorSeed => FloorSeeds.For(RunSeed, CurrentFloor);

        /// <summary>True once the players have climbed past the last floor.</summary>
        public bool HasEscaped => CurrentFloor <= 0;

        /// <summary>
        /// What a player carries; a player who has just joined carries nothing.
        /// Do not keep the result: a new run starts with new items.
        /// </summary>
        public PlayerItems ItemsOf(ulong clientId)
        {
            if (!_items.TryGetValue(clientId, out PlayerItems items))
            {
                items = new PlayerItems();
                _items.Add(clientId, items);
            }

            return items;
        }

        public void StartNewRun(int runSeed) => Restore(runSeed, StartingFloor, new PlayerItems());

        /// <summary>Continues a saved run. Everyone except the host starts without items.</summary>
        public void Restore(int runSeed, int floor, PlayerItems hostItems)
        {
            RunSeed = runSeed;
            CurrentFloor = floor;
            _items.Clear();
            _items.Add(HostId, hostItems);
        }

        /// <summary>Moves a client to the floor the host is on.</summary>
        public void FollowHost(int runSeed, int floor)
        {
            RunSeed = runSeed;
            CurrentFloor = floor;
        }

        /// <summary>Moves to the next floor. Maps only cover the floor they were found on.</summary>
        public void DescendFloor()
        {
            CurrentFloor--;
            foreach (PlayerItems items in _items.Values) items.DropMap();
        }

        /// <summary>Forgets a player who left the game.</summary>
        public void RemovePlayer(ulong clientId)
        {
            if (clientId != HostId) _items.Remove(clientId);
        }
    }
}
