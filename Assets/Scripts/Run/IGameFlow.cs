namespace EscapeFromDungeon.Run
{
    /// <summary>
    /// Game-level events that end a floor or the run. Implemented by GameManager.
    /// </summary>
    public interface IGameFlow
    {
        /// <summary>The whole team is at the exit of the current floor.</summary>
        void ReachExit();

        /// <summary>A player was caught; the run is lost.</summary>
        void GameOver();
    }
}
