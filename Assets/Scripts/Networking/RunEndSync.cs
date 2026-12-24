using System;
using Unity.Collections;
using Unity.Netcode;
using VContainer.Unity;

namespace EscapeFromDungeon.Networking
{
    /// <summary>Tells the clients that the host's run has been won.</summary>
    public sealed class RunEndSync : IStartable, IDisposable
    {
        private const string VictoryMessage = "EFD.Victory"; // host -> all clients

        private readonly NetworkManager _networkManager;
        private readonly NetworkSession _session;
        private CustomMessagingManager _messages;

        public RunEndSync(NetworkManager networkManager, NetworkSession session)
        {
            _networkManager = networkManager;
            _session = session;
        }

        /// <summary>Raised on clients when the team has escaped.</summary>
        public event Action Victory;

        public void Start()
        {
            if (!_session.IsRemoteClient) return;

            _messages = _networkManager.CustomMessagingManager;
            _messages?.RegisterNamedMessageHandler(VictoryMessage, OnVictory);
        }

        public void Dispose() => _messages?.UnregisterNamedMessageHandler(VictoryMessage);

        /// <summary>Host only.</summary>
        public void AnnounceVictory()
        {
            if (!_session.IsActive) return;

            using var writer = new FastBufferWriter(sizeof(byte), Allocator.Temp);
            writer.WriteValueSafe((byte)0); // no content, but never send an empty message
            foreach (ulong clientId in _networkManager.ConnectedClientsIds)
            {
                if (clientId == NetworkManager.ServerClientId) continue;
                _networkManager.CustomMessagingManager.SendNamedMessage(VictoryMessage, clientId, writer);
            }
        }

        private void OnVictory(ulong senderId, FastBufferReader reader) => Victory?.Invoke();
    }
}
