using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace EscapeFromDungeon.Controls
{
    /// <summary>
    /// Reads gameplay input from the "Player" map of the input actions asset.
    /// The only place that knows action names; gameplay code asks for intents.
    /// Enables the map on creation. It does not disable it on dispose: the asset is shared
    /// (project-wide actions) and a reloaded scene could get its new reader before the old
    /// scope is destroyed, which would leave input disabled.
    /// </summary>
    public sealed class PlayerInputReader
    {
        public const string MapName = "Player";

        private readonly InputActionMap _map;
        private readonly InputAction _move;
        private readonly InputAction _look;
        private readonly InputAction _sprint;
        private readonly InputAction _interact;
        private readonly InputAction _flashlight;
        private readonly InputAction _reload;
        private readonly InputAction _openMap;
        private readonly InputAction _adrenaline;
        private readonly InputAction _pause;

        public PlayerInputReader(InputActionAsset actions)
        {
            if (actions == null) throw new ArgumentNullException(nameof(actions));

            _map = actions.FindActionMap(MapName, throwIfNotFound: true);
            _move = _map.FindAction("Move", throwIfNotFound: true);
            _look = _map.FindAction("Look", throwIfNotFound: true);
            _sprint = _map.FindAction("Sprint", throwIfNotFound: true);
            _interact = _map.FindAction("Interact", throwIfNotFound: true);
            _flashlight = _map.FindAction("Flashlight", throwIfNotFound: true);
            _reload = _map.FindAction("Reload", throwIfNotFound: true);
            _openMap = _map.FindAction("Map", throwIfNotFound: true);
            _adrenaline = _map.FindAction("Adrenaline", throwIfNotFound: true);
            _pause = _map.FindAction("Pause", throwIfNotFound: true);

            _map.Enable();
        }

        /// <summary>
        /// While true everything except Pause reads as not pressed. For the pause menu in co-op,
        /// where the game goes on behind it.
        /// </summary>
        public bool IsBlocked { get; set; }

        /// <summary>Movement direction, x = strafe, y = forward. Length is at most 1.</summary>
        public Vector2 Move => IsBlocked ? Vector2.zero : Vector2.ClampMagnitude(_move.ReadValue<Vector2>(), 1f);

        /// <summary>Camera rotation for this frame in degrees (x = yaw, y = pitch).</summary>
        public Vector2 ReadLookDegrees(float sensitivity, float deltaTime)
        {
            if (IsBlocked) return Vector2.zero;

            bool isPointer = _look.activeControl?.device is Pointer;
            return LookScaling.ToDegrees(_look.ReadValue<Vector2>(), isPointer, sensitivity, deltaTime);
        }

        public bool IsSprintHeld => !IsBlocked && _sprint.IsPressed();

        public bool InteractPressed => !IsBlocked && _interact.WasPressedThisFrame();
        public bool FlashlightPressed => !IsBlocked && _flashlight.WasPressedThisFrame();
        public bool ReloadPressed => !IsBlocked && _reload.WasPressedThisFrame();
        public bool MapPressed => !IsBlocked && _openMap.WasPressedThisFrame();
        public bool AdrenalinePressed => !IsBlocked && _adrenaline.WasPressedThisFrame();
        public bool PausePressed => _pause.WasPressedThisFrame();
    }
}
