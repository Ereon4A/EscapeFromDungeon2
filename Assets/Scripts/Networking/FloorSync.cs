using System;
using System.Collections.Generic;
using System.Linq;
using EscapeFromDungeon.Generation;
using EscapeFromDungeon.Run;
using EscapeFromDungeon.World;
using Unity.Collections;
using Unity.Netcode;
using UnityEngine;
using VContainer.Unity;

namespace EscapeFromDungeon.Networking
{
    /// <summary>
    /// Gives every player the same floor. The host builds it right away; a client first asks the host
    /// for the seed, the floor number and which gates and chests are open, then builds the same floor locally.
    /// After that only gate shifts and opened chests are sent. The level itself never goes over the network.
    /// </summary>
    public sealed class FloorSync : IStartable, ITickable, IDisposable
    {
        private const string RequestMessage = "EFD.FloorRequest"; // client -> host
        private const string ReadyMessage = "EFD.FloorReady"; // client -> host
        private const string StateMessage = "EFD.FloorState"; // host -> one client
        private const string ShiftMessage = "EFD.GateShift"; // host -> all clients

        private const string ChestMessage = "EFD.ChestOpened"; // host -> all clients

        // The host drops requests that arrive while it is between two scenes, so ask until it answers
        private const float RequestInterval = 1f;

        private const int InitialMessageSize = 256;
        private const int MaxMessageSize = 1024; // must fit in one packet

        private readonly NetworkManager _networkManager;
        private readonly NetworkSession _session;
        private readonly RunState _runState;
        private readonly LevelBuilder _level;
        private readonly MazeShiftDirector _shifts;
        private readonly ChestDirector _chests;

        // What the level in the scene was built from. RunState moves on before the next scene loads
        // (next floor, new run after a game over), so it cannot identify the current level.
        private int _builtRunSeed;
        private int _builtFloor;

        private CustomMessagingManager _messages;
        private bool _waitingForHost;
        private float _nextRequestTime;

        /// <summary>Raised on the host when a player, the host included, has built the current floor.</summary>
        public event Action<ulong> PlayerReady;

        public FloorSync(NetworkManager networkManager, NetworkSession session, RunState runState, LevelBuilder level,
            MazeShiftDirector shifts, ChestDirector chests)
        {
            _networkManager = networkManager;
            _session = session;
            _runState = runState;
            _level = level;
            _shifts = shifts;
            _chests = chests;
        }

        public void Start()
        {
            if (!_session.IsActive) return; // hosting failed; the session goes back to the menu

            _messages = _networkManager.CustomMessagingManager;
            if (_session.IsRemoteClient)
            {
                _messages.RegisterNamedMessageHandler(StateMessage, OnFloorState);
                _messages.RegisterNamedMessageHandler(ShiftMessage, OnGateShift);
                _messages.RegisterNamedMessageHandler(ChestMessage, OnChestOpened);
                _waitingForHost = true;
                return;
            }

            Build(null, null);

            // Registered after the build, so a request is never answered with a half-built floor
            _messages.RegisterNamedMessageHandler(RequestMessage, OnFloorRequest);
            _messages.RegisterNamedMessageHandler(ReadyMessage, OnFloorReady);
            _shifts.Shifted += SendGateShift;
            _chests.Opened += SendChestOpened;
            PlayerReady?.Invoke(NetworkManager.ServerClientId);
        }

        public void Tick()
        {
            if (!_waitingForHost || !_session.IsActive || Time.unscaledTime < _nextRequestTime) return;

            _nextRequestTime = Time.unscaledTime + RequestInterval;
            SendToHost(RequestMessage);
        }

        public void Dispose()
        {
            _shifts.Shifted -= SendGateShift;
            _chests.Opened -= SendChestOpened;
            if (_messages == null) return;

            _messages.UnregisterNamedMessageHandler(RequestMessage);
            _messages.UnregisterNamedMessageHandler(ReadyMessage);
            _messages.UnregisterNamedMessageHandler(StateMessage);
            _messages.UnregisterNamedMessageHandler(ShiftMessage);
            _messages.UnregisterNamedMessageHandler(ChestMessage);
        }

        private void Build(bool[] openGates, bool[] openChests)
        {
            _level.Build(openGates, openChests);
            _builtRunSeed = _runState.RunSeed;
            _builtFloor = _runState.CurrentFloor;
        }

        // ---- Host ----

        private void OnFloorRequest(ulong clientId, FastBufferReader reader)
        {
            using var writer = new FastBufferWriter(InitialMessageSize, Allocator.Temp, MaxMessageSize);
            WriteFloorId(writer);
            writer.WriteValueSafe(_level.Gates.Snapshot());
            writer.WriteValueSafe(_level.Chests.Select(chest => chest.IsOpen).ToArray());
            _messages.SendNamedMessage(StateMessage, clientId, writer);
        }

        private void OnFloorReady(ulong clientId, FastBufferReader reader)
        {
            // A client that has just been left behind by the next floor will report again from there
            reader.ReadValueSafe(out int runSeed);
            reader.ReadValueSafe(out int floor);
            if (runSeed == _builtRunSeed && floor == _builtFloor) PlayerReady?.Invoke(clientId);
        }

        private void SendGateShift(IReadOnlyList<GateChange> changes)
        {
            if (!_session.IsActive || changes.Count == 0) return;

            using var writer = new FastBufferWriter(InitialMessageSize, Allocator.Temp, MaxMessageSize);
            WriteFloorId(writer);
            writer.WriteValueSafe(changes.Count);
            foreach (GateChange change in changes)
            {
                writer.WriteValueSafe(change.Gate);
                writer.WriteValueSafe(change.Open);
            }

            SendToClients(ShiftMessage, writer);
        }

        private void SendChestOpened(int chest)
        {
            if (!_session.IsActive) return;

            using var writer = new FastBufferWriter(3 * sizeof(int), Allocator.Temp);
            WriteFloorId(writer);
            writer.WriteValueSafe(chest);
            SendToClients(ChestMessage, writer);
        }

        private void SendToClients(string message, FastBufferWriter writer)
        {
            foreach (ulong clientId in _networkManager.ConnectedClientsIds)
            {
                if (clientId != NetworkManager.ServerClientId) _messages.SendNamedMessage(message, clientId, writer);
            }
        }

        private void WriteFloorId(FastBufferWriter writer)
        {
            writer.WriteValueSafe(_builtRunSeed);
            writer.WriteValueSafe(_builtFloor);
        }

        // ---- Client ----

        private void OnFloorState(ulong senderId, FastBufferReader reader)
        {
            if (!_waitingForHost) return; // answer to a repeated request
            _waitingForHost = false;

            reader.ReadValueSafe(out int runSeed);
            reader.ReadValueSafe(out int floor);
            reader.ReadValueSafe(out bool[] openGates);
            reader.ReadValueSafe(out bool[] openChests);

            // Built right here, not on the next tick: a shift sent just after this message must find the gates in place
            _runState.FollowHost(runSeed, floor);
            Build(openGates, openChests);
            SendToHost(ReadyMessage);
        }

        private void SendToHost(string message)
        {
            using var writer = new FastBufferWriter(2 * sizeof(int), Allocator.Temp);
            WriteFloorId(writer); // means nothing in a request, but the host needs it to check a "ready"
            _messages.SendNamedMessage(message, NetworkManager.ServerClientId, writer);
        }

        private void OnGateShift(ulong senderId, FastBufferReader reader)
        {
            if (!IsAboutThisFloor(reader)) return;

            reader.ReadValueSafe(out int count);
            var changes = new List<GateChange>();
            for (int i = 0; i < count; i++)
            {
                reader.ReadValueSafe(out int gate);
                reader.ReadValueSafe(out bool open);
                changes.Add(new GateChange(gate, open));
            }

            _level.ShiftGates(changes);
        }

        private void OnChestOpened(ulong senderId, FastBufferReader reader)
        {
            if (!IsAboutThisFloor(reader)) return;

            reader.ReadValueSafe(out int chest);
            _level.Chests[chest].Open();
        }

        private bool IsAboutThisFloor(FastBufferReader reader)
        {
            if (_waitingForHost) return false; // the floor state we are waiting for will already include this change

            reader.ReadValueSafe(out int runSeed);
            reader.ReadValueSafe(out int floor);
            return runSeed == _builtRunSeed && floor == _builtFloor;
        }
    }
}
