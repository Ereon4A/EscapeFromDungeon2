using System;
using EscapeFromDungeon.Controls;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;

namespace EscapeFromDungeon.Tests
{
    /// <summary>
    /// Checks that the project's input asset contains every action the reader needs.
    /// Works on a copy so the real (project-wide) asset is never enabled by the tests.
    /// </summary>
    public class PlayerInputReaderTests
    {
        private const string AssetPath = "Assets/InputSystem_Actions.inputactions";

        private InputActionAsset _copy;

        [SetUp]
        public void SetUp()
        {
            var original = AssetDatabase.LoadAssetAtPath<InputActionAsset>(AssetPath);
            Assert.That(original, Is.Not.Null, $"Input actions asset not found at {AssetPath}");
            _copy = InputActionAsset.FromJson(original.ToJson());
        }

        [TearDown]
        public void TearDown()
        {
            if (_copy != null)
            {
                _copy.Disable();
                UnityEngine.Object.DestroyImmediate(_copy);
            }
        }

        [Test]
        public void ProjectAsset_HasAllActionsTheReaderNeeds()
        {
            Assert.DoesNotThrow(() => new PlayerInputReader(_copy));
        }

        [Test]
        public void ProjectAsset_InteractIsAnInstantPress()
        {
            InputAction interact = _copy.FindAction($"{PlayerInputReader.MapName}/Interact", throwIfNotFound: true);

            Assert.That(interact.interactions, Is.Empty, "A Hold interaction would delay opening chests");
        }

        [Test]
        public void Constructor_EnablesPlayerMap()
        {
            new PlayerInputReader(_copy);

            Assert.That(_copy.FindActionMap(PlayerInputReader.MapName).enabled, Is.True);
        }

        [Test]
        public void Constructor_MissingAction_Throws()
        {
            var incomplete = ScriptableObject.CreateInstance<InputActionAsset>();
            try
            {
                incomplete.AddActionMap(PlayerInputReader.MapName).AddAction("Move");

                Assert.Throws<ArgumentException>(() => new PlayerInputReader(incomplete));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(incomplete);
            }
        }

        [Test]
        public void Constructor_NullAsset_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => new PlayerInputReader(null));
        }
    }
}
