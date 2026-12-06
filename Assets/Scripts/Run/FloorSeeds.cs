namespace EscapeFromDungeon.Run
{
    /// <summary>
    /// Derives the generation seed of a floor from the run seed.
    /// Must give the same result on every machine and .NET runtime, because in multiplayer
    /// only the run seed and the floor number are sent over the network.
    /// So no string.GetHashCode / HashCode.Combine here: those are randomized per process.
    /// </summary>
    public static class FloorSeeds
    {
        public static int For(int runSeed, int floor)
        {
            unchecked
            {
                uint x = (uint)runSeed * 0x9E3779B1u ^ (uint)floor * 0x85EBCA77u;

                // MurmurHash3 finalizer: spreads small input changes over all bits
                x ^= x >> 16;
                x *= 0x85EBCA6Bu;
                x ^= x >> 13;
                x *= 0xC2B2AE35u;
                x ^= x >> 16;

                return (int)x;
            }
        }
    }
}
