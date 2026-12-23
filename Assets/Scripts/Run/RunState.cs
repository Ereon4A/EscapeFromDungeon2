using System;

namespace EscapeFromDungeon.Run
{
    /// <summary>
    /// State of the current run: which floor the players are on and what they carry.
    /// Lives in the project scope so it survives scene reloads between floors.
    /// </summary>
    public sealed class RunState
    {
        public const int StartingFloor = 100;

        /// <summary>Seed chosen when the run starts. Every floor layout is derived from it.</summary>
        public int RunSeed { get; private set; }

        public int CurrentFloor { get; private set; } = StartingFloor;
        public int Batteries { get; private set; }
        public int Adrenaline { get; private set; }
        public bool HasMap { get; private set; }

        /// <summary>Seed for generating the current floor.</summary>
        public int FloorSeed => FloorSeeds.For(RunSeed, CurrentFloor);

        /// <summary>True once the players have climbed past the last floor.</summary>
        public bool HasEscaped => CurrentFloor <= 0;

        public void StartNewRun(int runSeed)
        {
            RunSeed = runSeed;
            CurrentFloor = StartingFloor;
            Batteries = 0;
            Adrenaline = 0;
            HasMap = false;
        }

        public void Restore(int runSeed, int floor, int batteries, int adrenaline, bool hasMap)
        {
            if (batteries < 0) throw new ArgumentOutOfRangeException(nameof(batteries));
            if (adrenaline < 0) throw new ArgumentOutOfRangeException(nameof(adrenaline));

            RunSeed = runSeed;
            CurrentFloor = floor;
            Batteries = batteries;
            Adrenaline = adrenaline;
            HasMap = hasMap;
        }

        /// <summary>
        /// Moves a client to the floor the host is on. Items are kept while it is the same run;
        /// as in <see cref="DescendFloor"/>, the map is lost with the floor.
        /// </summary>
        public void FollowHost(int runSeed, int floor)
        {
            if (runSeed != RunSeed) StartNewRun(runSeed);
            if (floor == CurrentFloor) return;

            CurrentFloor = floor;
            HasMap = false;
        }

        /// <summary>Moves to the next floor. The map only covers the floor it was found on.</summary>
        public void DescendFloor()
        {
            CurrentFloor--;
            HasMap = false;
        }

        public void AddBattery() => Batteries++;

        public bool TryUseBattery()
        {
            if (Batteries <= 0) return false;
            Batteries--;
            return true;
        }

        public void AddAdrenaline() => Adrenaline++;

        public bool TryUseAdrenaline()
        {
            if (Adrenaline <= 0) return false;
            Adrenaline--;
            return true;
        }

        public void GiveMap() => HasMap = true;
    }
}
