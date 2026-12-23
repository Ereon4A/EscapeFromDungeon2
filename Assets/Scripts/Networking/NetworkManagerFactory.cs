using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using UnityEngine;

namespace EscapeFromDungeon.Networking
{
    /// <summary>
    /// Creates the NetworkManager from code, so it exists no matter which scene the game starts from
    /// and no scene can end up with a second one. Netcode itself keeps it alive between scenes.
    /// </summary>
    public static class NetworkManagerFactory
    {
        // The default of 60 attempts (one per second) is too long to stare at "Connecting..."
        private const int MaxConnectAttempts = 10;

        public static NetworkManager Create(NetworkPrefabsList prefabs)
        {
            var gameObject = new GameObject("NetworkManager");

            var transport = gameObject.AddComponent<UnityTransport>();
            transport.MaxConnectAttempts = MaxConnectAttempts;

            var networkManager = gameObject.AddComponent<NetworkManager>();
            networkManager.NetworkConfig = new NetworkConfig
            {
                NetworkTransport = transport,
                EnableSceneManagement = true
            };

            networkManager.NetworkConfig.Prefabs.NetworkPrefabsLists.Add(prefabs);

            return networkManager;
        }
    }
}
