using EscapeFromDungeon.Run;

namespace EscapeFromDungeon.Saving
{
    /// <summary>
    /// Persists run progress between sessions.
    /// </summary>
    public interface ISaveService
    {
        bool HasSave { get; }

        void Save(RunState runState);

        /// <summary>Loads the saved run into <paramref name="runState"/>. Returns false if there is no save.</summary>
        bool TryLoad(RunState runState);

        /// <summary>Deletes the saved run. Other preferences (audio, sensitivity) are kept.</summary>
        void Clear();
    }
}
