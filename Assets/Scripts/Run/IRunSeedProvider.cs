namespace EscapeFromDungeon.Run
{
    /// <summary>
    /// Supplies the seed for a new run. The only non-deterministic step of level generation:
    /// everything after it is derived from this seed.
    /// </summary>
    public interface IRunSeedProvider
    {
        int NextRunSeed();
    }
}
