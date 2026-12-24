using System;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using UnityEngine;
using UnityEngine.SceneManagement;
using VContainer.Unity;

namespace EscapeFromDungeon.Networking
{
    /// <summary>
    /// The network session of this machine: hosting, joining, leaving and changing scenes for everyone.
    /// Solo play is a host nobody has joined, so the rest of the game never needs an offline code path.
    /// Lives in the project scope, so it survives scene loads.
    /// </summary>
    public sealed class NetworkSession : ITickable, IDisposable
    {
        public const string MenuScene = "MainMenu";
        public const string GameScene = "SampleScene";

        // Only this computer can connect until Relay is added
        private const string LocalAddress = "127.0.0.1";
        private const ushort Port = 7777;

        private readonly NetworkManager _networkManager;
        private bool _isLeaving;
        private bool _connectionLost;

        public NetworkSession(NetworkManager networkManager)
        {
            _networkManager = networkManager;
            _networkManager.OnClientStopped += OnClientStopped;
        }

        /// <summary>True while hosting, connected or still connecting.</summary>
        public bool IsActive => _networkManager.IsListening;

        /// <summary>True when another machine runs the game, so this one must not decide anything about the run.</summary>
        public bool IsRemoteClient => _networkManager.IsClient && !_networkManager.IsServer;

        /// <summary>True when nobody else is in the game.</summary>
        public bool IsAlone => _networkManager.ConnectedClientsIds.Count <= 1;

        /// <summary>Why the last session failed or ended; empty if nothing went wrong.</summary>
        public string LastError { get; private set; } = "";

        public bool StartHost()
        {
            LastError = "";
            Transport.SetConnectionData(LocalAddress, Port, LocalAddress);
            if (_networkManager.StartHost()) return true;

            LastError = $"Could not host: port {Port} may be used by another copy of the game.";
            _connectionLost = true; // there is no playing without a session: go back to the menu
            Debug.LogError(LastError);
            return false;
        }

        /// <summary>Starts connecting to a host on this computer. The host then tells us which scene to load.</summary>
        public bool JoinLocalhost()
        {
            LastError = "";
            Transport.SetConnectionData(LocalAddress, Port);
            if (_networkManager.StartClient()) return true;

            LastError = "Could not start connecting.";
            Debug.LogError(LastError);
            return false;
        }

        /// <summary>Ends the session. Netcode finishes the shutdown on its next update.</summary>
        public void Leave()
        {
            if (!IsActive) return;

            _isLeaving = true;
            _networkManager.Shutdown();
        }

        /// <summary>
        /// Loads a scene for every player. Returns false if it did not start:
        /// only the host may change scenes, and only one change runs at a time.
        /// </summary>
        public bool LoadScene(string sceneName)
        {
            if (!IsActive || IsRemoteClient) return false;

            SceneEventProgressStatus status = _networkManager.SceneManager.LoadScene(sceneName, LoadSceneMode.Single);
            if (status == SceneEventProgressStatus.Started) return true;

            Debug.LogWarning($"Scene '{sceneName}' was not loaded: {status}.");
            return false;
        }

        /// <summary>
        /// Returns to the menu when the session is gone. Done here rather than in the callback, because Netcode
        /// also raises it while the application quits, when no scene should be loaded any more.
        /// </summary>
        public void Tick()
        {
            if (!_connectionLost) return;
            _connectionLost = false;

            if (SceneManager.GetActiveScene().name != MenuScene) SceneManager.LoadScene(MenuScene);
        }

        public void Dispose()
        {
            if (_networkManager != null) _networkManager.OnClientStopped -= OnClientStopped;
        }

        private UnityTransport Transport => (UnityTransport)_networkManager.NetworkConfig.NetworkTransport;

        private void OnClientStopped(bool wasHost)
        {
            bool expected = _isLeaving;
            _isLeaving = false;
            if (expected) return;

            string reason = _networkManager.DisconnectReason;
            LastError = string.IsNullOrEmpty(reason) ? wasHost ? "The network connection failed." : "Connection to the host was lost." : reason;
            _connectionLost = true;
        }
    }
}
