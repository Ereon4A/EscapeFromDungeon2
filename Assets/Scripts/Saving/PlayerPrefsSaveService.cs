using EscapeFromDungeon.Run;
using UnityEngine;
using VContainer;

namespace EscapeFromDungeon.Saving
{
    /// <summary>
    /// Stores run progress in PlayerPrefs. Key names match v1 so existing saves keep working.
    /// </summary>
    public sealed class PlayerPrefsSaveService : ISaveService
    {
        private readonly string _runSeedKey;
        private readonly string _floorKey;
        private readonly string _batteriesKey;
        private readonly string _adrenalineKey;
        private readonly string _hasMapKey;

        [Inject]
        public PlayerPrefsSaveService() : this(string.Empty)
        {
        }

        /// <param name="keyPrefix">Prepended to every key; lets tests use their own keys.</param>
        public PlayerPrefsSaveService(string keyPrefix)
        {
            _runSeedKey = keyPrefix + "SavedRunSeed";
            _floorKey = keyPrefix + "SavedFloor";
            _batteriesKey = keyPrefix + "SavedBatteries";
            _adrenalineKey = keyPrefix + "SavedAdrenaline";
            _hasMapKey = keyPrefix + "SavedHasMap";
        }

        public bool HasSave => PlayerPrefs.HasKey(_floorKey);

        public void Save(RunState runState)
        {
            PlayerPrefs.SetInt(_runSeedKey, runState.RunSeed);
            PlayerPrefs.SetInt(_floorKey, runState.CurrentFloor);
            PlayerPrefs.SetInt(_batteriesKey, runState.HostItems.Batteries);
            PlayerPrefs.SetInt(_adrenalineKey, runState.HostItems.Adrenaline);
            PlayerPrefs.SetInt(_hasMapKey, runState.HostItems.HasMap ? 1 : 0);
            PlayerPrefs.Save();
        }

        public bool TryLoad(RunState runState)
        {
            if (!HasSave) return false;

            // Saves from before seeds existed have no seed key and fall back to 0
            runState.Restore(
                PlayerPrefs.GetInt(_runSeedKey, 0),
                PlayerPrefs.GetInt(_floorKey, RunState.StartingFloor),
                new PlayerItems(
                    Mathf.Max(0, PlayerPrefs.GetInt(_batteriesKey, 0)),
                    Mathf.Max(0, PlayerPrefs.GetInt(_adrenalineKey, 0)),
                    PlayerPrefs.GetInt(_hasMapKey, 0) == 1));
            return true;
        }

        public void Clear()
        {
            PlayerPrefs.DeleteKey(_runSeedKey);
            PlayerPrefs.DeleteKey(_floorKey);
            PlayerPrefs.DeleteKey(_batteriesKey);
            PlayerPrefs.DeleteKey(_adrenalineKey);
            PlayerPrefs.DeleteKey(_hasMapKey);
            PlayerPrefs.Save();
        }
    }
}
