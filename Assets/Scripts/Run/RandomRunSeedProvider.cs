using System;

namespace EscapeFromDungeon.Run
{
    /// <summary>
    /// Picks a fresh random seed for every new run.
    /// </summary>
    public sealed class RandomRunSeedProvider : IRunSeedProvider
    {
        public int NextRunSeed() => Guid.NewGuid().GetHashCode();
    }
}
