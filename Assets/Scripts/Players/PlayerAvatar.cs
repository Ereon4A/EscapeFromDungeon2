using Unity.Netcode;
using UnityEngine;
using VContainer;

namespace EscapeFromDungeon.Players
{
    /// <summary>
    /// A player on the network. On its owner's machine it switches on the camera, controls and inventory.
    /// Everywhere else it is a puppet: position comes from NetworkTransform, while the look direction
    /// and the flashlight come from here.
    /// </summary>
    [RequireComponent(typeof(PlayerController), typeof(PlayerInventory), typeof(CharacterController))]
    public class PlayerAvatar : NetworkBehaviour
    {
        private const string LocalPlayerTag = "Player";
        private const string OtherPlayerTag = "Untagged";
        private const string HiddenModelLayer = "HiddenPlayer"; // the player camera does not draw this layer

        private const float PitchSpeed = 360f; // degrees per second
        private const float AnimationBlendSpeed = 6f;

        private static readonly int SpeedParameter = Animator.StringToHash("Speed");

        private readonly NetworkVariable<float> _pitch =
            new NetworkVariable<float>(writePerm: NetworkVariableWritePermission.Owner);
        private readonly NetworkVariable<bool> _flashlightOn =
            new NetworkVariable<bool>(true, writePerm: NetworkVariableWritePermission.Owner);

        private PlayerRegistry _players;
        private PlayerController _controller;
        private PlayerInventory _inventory;
        private CharacterController _body;
        private Camera _camera;
        private AudioListener _listener;
        private Animator _animator;
        private Vector3 _lastPosition;
        private float _animationSpeed;

        [Inject]
        public void Construct(PlayerRegistry players)
        {
            _players = players;
        }

        private void Awake()
        {
            _controller = GetComponent<PlayerController>();
            _inventory = GetComponent<PlayerInventory>();
            _body = GetComponent<CharacterController>();
            _camera = GetComponentInChildren<Camera>();
            _listener = GetComponentInChildren<AudioListener>();
            _animator = GetComponentInChildren<Animator>();

            SetControlledHere(false); // until the network says whose player this is
        }

        public override void OnNetworkSpawn()
        {
            if (IsOwner) SetControlledHere(true);
            else ShowModel();

            // Players walk through each other, so nobody can block a corridor
            foreach (PlayerAvatar other in _players.All) Physics.IgnoreCollision(_body, other._body);

            _lastPosition = transform.position;
            _players.Add(this);
        }

        public override void OnNetworkDespawn()
        {
            _players.Remove(this);
        }

        private void Update()
        {
            if (!IsSpawned) return;

            if (IsOwner)
            {
                _pitch.Value = _controller.Pitch;
                _flashlightOn.Value = _inventory.IsFlashlightOn;
                return;
            }

            // The flashlight hangs on the camera, so turning the (switched off) camera aims it
            _camera.transform.localRotation = Quaternion.RotateTowards(_camera.transform.localRotation,
                Quaternion.Euler(_pitch.Value, 0f, 0f), PitchSpeed * Time.deltaTime);
            _inventory.ShowFlashlight(_flashlightOn.Value);
            AnimateFromMovement();
        }

        private void AnimateFromMovement()
        {
            if (_animator == null || Time.deltaTime <= 0f) return;

            Vector3 step = transform.position - _lastPosition;
            _lastPosition = transform.position;
            step.y = 0f;

            // The same 0..1 range PlayerController feeds the animator with
            float speed = Mathf.Clamp01(step.magnitude / Time.deltaTime / _controller.walkSpeed);
            _animationSpeed = Mathf.MoveTowards(_animationSpeed, speed, AnimationBlendSpeed * Time.deltaTime);
            _animator.SetFloat(SpeedParameter, _animationSpeed);
        }

        private void SetControlledHere(bool controlled)
        {
            _camera.enabled = controlled;
            _listener.enabled = controlled;
            _controller.enabled = controlled;
            _inventory.enabled = controlled;

            // Chests, the exit and enemies look for this tag; for now they only deal with the player at this computer
            gameObject.tag = controlled ? LocalPlayerTag : OtherPlayerTag;
        }

        /// <summary>The model is hidden from its own player's camera; other players have to see it.</summary>
        private void ShowModel()
        {
            int hidden = LayerMask.NameToLayer(HiddenModelLayer);
            foreach (Transform part in GetComponentsInChildren<Transform>(includeInactive: true))
            {
                if (part.gameObject.layer == hidden) part.gameObject.layer = 0;
            }
        }
    }
}
