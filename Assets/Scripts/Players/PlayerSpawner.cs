using System;
using System.Collections.Generic;
using EscapeFromDungeon.Networking;
using EscapeFromDungeon.Run;
using EscapeFromDungeon.World;
using Unity.Netcode;
using UnityEngine;
using VContainer;
using VContainer.Unity;
using Object = UnityEngine.Object;

namespace EscapeFromDungeon.Players
{
    /// <summary>
    /// Gives every player a body on the floor. The host spawns a player once that player has built the level,
    /// and only shows it to machines that have built theirs, so nobody appears in an empty scene.
    /// Players are destroyed with the scene and spawned again on the next floor.
    /// Also makes Netcode create them through VContainer, so they get their dependencies on every machine.
    /// </summary>
    public sealed class PlayerSpawner : IStartable, IDisposable, INetworkPrefabInstanceHandler
    {
        private readonly NetworkManager _networkManager;
        private readonly FloorSync _floor;
        private readonly LevelBuilder _level;
        private readonly RunState _runState;
        private readonly IObjectResolver _resolver;
        private readonly PlayerAvatar _prefab;

        private readonly HashSet<ulong> _ready = new HashSet<ulong>();
        private readonly List<NetworkObject> _spawned = new List<NetworkObject>();

        public PlayerSpawner(NetworkManager networkManager, FloorSync floor, LevelBuilder level, RunState runState,
            IObjectResolver resolver, PlayerAvatar prefab)
        {
            _networkManager = networkManager;
            _floor = floor;
            _level = level;
            _runState = runState;
            _resolver = resolver;
            _prefab = prefab;
        }

        public void Start()
        {
            _networkManager.PrefabHandler.AddHandler(_prefab.gameObject, this);
            _networkManager.OnClientDisconnectCallback += OnClientDisconnected;
            _floor.PlayerReady += OnPlayerReady; // raised only on the host
        }

        public void Dispose()
        {
            _floor.PlayerReady -= OnPlayerReady;
            if (_networkManager == null) return; // the application is quitting

            _networkManager.OnClientDisconnectCallback -= OnClientDisconnected;
            _networkManager.PrefabHandler.RemoveHandler(_prefab.gameObject);
        }

        NetworkObject INetworkPrefabInstanceHandler.Instantiate(ulong ownerClientId, Vector3 position, Quaternion rotation) =>
            Create(position, rotation);

        void INetworkPrefabInstanceHandler.Destroy(NetworkObject networkObject) => Object.Destroy(networkObject.gameObject);

        private void OnPlayerReady(ulong clientId)
        {
            if (!_ready.Add(clientId)) return;

            // Players who were here first become visible to the new one
            _spawned.RemoveAll(player => player == null);
            foreach (NetworkObject other in _spawned) Show(other, clientId);

            NetworkObject player = Create(_level.PlayerSpawnPoint(_spawned.Count), Quaternion.identity);
            player.SpawnWithObservers = false;
            player.SpawnAsPlayerObject(clientId, destroyWithScene: true);
            _spawned.Add(player);

            foreach (ulong viewer in _ready) Show(player, viewer);
        }

        private static void Show(NetworkObject player, ulong clientId)
        {
            if (!player.IsNetworkVisibleTo(clientId)) player.NetworkShow(clientId);
        }

        // Netcode removes the body of a player who left
        private void OnClientDisconnected(ulong clientId)
        {
            _ready.Remove(clientId);
            _runState.RemovePlayer(clientId);
        }

        // The explicit null parent matters: without it VContainer reparents the object, which Netcode forbids before spawning
        private NetworkObject Create(Vector3 position, Quaternion rotation) =>
            _resolver.Instantiate(_prefab, position, rotation, null).GetComponent<NetworkObject>();
    }
}
