using EscapeFromDungeon.Run;
using EscapeFromDungeon.Saving;
using NUnit.Framework;
using UnityEngine;

namespace EscapeFromDungeon.Tests
{
    /// <summary>
    /// Uses a key prefix so the tests never touch the real save or settings.
    /// </summary>
    public class PlayerPrefsSaveServiceTests
    {
        private const string Prefix = "EfdTests_";
        private const string FloorKey = Prefix + "SavedFloor";
        private const string UnrelatedKey = Prefix + "MouseSensitivity";

        private PlayerPrefsSaveService _service;

        [SetUp]
        public void SetUp()
        {
            _service = new PlayerPrefsSaveService(Prefix);
            _service.Clear();
            PlayerPrefs.DeleteKey(UnrelatedKey);
        }

        [TearDown]
        public void TearDown()
        {
            _service.Clear();
            PlayerPrefs.DeleteKey(UnrelatedKey);
            PlayerPrefs.Save();
        }

        [Test]
        public void HasSave_WithoutSave_IsFalse()
        {
            Assert.That(_service.HasSave, Is.False);
        }

        [Test]
        public void SaveThenTryLoad_RestoresSameState()
        {
            var saved = new RunState();
            saved.Restore(-987654, 42, new PlayerItems(3, 2, true));
            _service.Save(saved);

            var loaded = new RunState();
            bool result = _service.TryLoad(loaded);

            Assert.That(result, Is.True);
            Assert.That(_service.HasSave, Is.True);
            Assert.That(loaded.RunSeed, Is.EqualTo(-987654));
            Assert.That(loaded.CurrentFloor, Is.EqualTo(42));
            Assert.That(loaded.HostItems.Batteries, Is.EqualTo(3));
            Assert.That(loaded.HostItems.Adrenaline, Is.EqualTo(2));
            Assert.That(loaded.HostItems.HasMap, Is.True);
        }

        [Test]
        public void TryLoad_WithoutSave_ReturnsFalseAndKeepsState()
        {
            var state = new RunState();
            state.Restore(5, 7, new PlayerItems(1, 1, false));

            bool result = _service.TryLoad(state);

            Assert.That(result, Is.False);
            Assert.That(state.CurrentFloor, Is.EqualTo(7));
            Assert.That(state.HostItems.Batteries, Is.EqualTo(1));
        }

        [Test]
        public void TryLoad_SaveWithoutSeed_LoadsWithSeedZero()
        {
            // A save written before run seeds existed: only the floor and items
            PlayerPrefs.SetInt(FloorKey, 60);

            var state = new RunState();
            state.StartNewRun(999);
            bool result = _service.TryLoad(state);

            Assert.That(result, Is.True);
            Assert.That(state.CurrentFloor, Is.EqualTo(60));
            Assert.That(state.RunSeed, Is.Zero);
        }

        [Test]
        public void Clear_RemovesSaveButKeepsOtherPreferences()
        {
            _service.Save(new RunState());
            PlayerPrefs.SetFloat(UnrelatedKey, 55f);

            _service.Clear();

            Assert.That(_service.HasSave, Is.False);
            Assert.That(PlayerPrefs.GetFloat(UnrelatedKey), Is.EqualTo(55f));
        }
    }
}
