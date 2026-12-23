using System;
using System.Collections.Generic;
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
    /// for the seed, the floor number and which gates are open, then builds the same floor locally.
    /// After that only gate shifts are sent. The level itself never goes over the network.
    /// </summary>
    public sealed class FloorSync : IStartable, ITickable, IDisposable
    {
        private const string RequestMessage = "EFD.FloorRequest"; // client -> host
        private const string StateMessage = "EFD.FloorState"; // host -> one client
        private const string ShiftMessage = "EFD.GateShift"; // host -> all clients

        // The host drops requests that arrive while it is between two scenes, so ask until it answers
        private const float RequestInterval = 1f;

        private const int InitialMessageSize = 256;
        private const int MaxMessageSize = 1024; // must fit in one packet

        private readonly NetworkManager _networkManager;
        private readonly NetworkSession _session;
        private readonly RunState _runState;
        private readonly LevelBuilder _level;
        private readonly MazeShiftDirector _shifts;

        // What the level in the scene was built from. RunState moves on before the next scene loads
        // (next floor, new run after a game over), so it cannot identify the current level.
        private int _builtRunSeed;
        private int _builtFloor;

        private CustomMessagingManager _messages;
        private bool _waitingForHost;
        private float _nextRequestTime;

        public FloorSync(NetworkManager networkManager, NetworkSession session, RunState runState, LevelBuilder level,
            MazeShiftDirector shifts)
        {
            _networkManager = networkManager;
            _session = session;
            _runState = runState;
            _level = level;
            _shifts = shifts;
        }

        public void Start()
        {
            _messages = _networkManager.CustomMessagingManager; // null when hosting failed and we play without a session

            if (_session.IsRemoteClient)
            {
                _messages.RegisterNamedMessageHandler(StateMessage, OnFloorState);
                _messages.RegisterNamedMessageHandler(ShiftMessage, OnGateShift);
                _waitingForHost = true;
                return;
            }

            Build(null);
            if (_messages == null) return;

            // Registered after the build, so a request is never answered with a half-built floor
            _messages.RegisterNamedMessageHandler(RequestMessage, OnFloorRequest);
            _shifts.Shifted += SendGateShift;
        }

        public void Tick()
        {
            if (!_waitingForHost || !_session.IsActive || Time.unscaledTime < _nextRequestTime) return;

            _nextRequestTime = Time.unscaledTime + RequestInterval;
            using var writer = new FastBufferWriter(sizeof(byte), Allocator.Temp);
            writer.WriteValueSafe((byte)0); // no content, but never send an empty message
            _messages.SendNamedMessage(RequestMessage, NetworkManager.ServerClientId, writer);
        }

        public void Dispose()
        {
            _shifts.Shifted -= SendGateShift;
            if (_messages == null) return;

            _messages.UnregisterNamedMessageHandler(RequestMessage);
            _messages.UnregisterNamedMessageHandler(StateMessage);
            _messages.UnregisterNamedMessageHandler(ShiftMessage);
        }

        private void Build(bool[] openGates)
        {
            _level.Build(openGates);
            _builtRunSeed = _runState.RunSeed;
            _builtFloor = _runState.CurrentFloor;
        }

        // ---- Host ----

        private void OnFloorRequest(ulong clientId, FastBufferReader reader)
        {
            using var writer = new FastBufferWriter(InitialMessageSize, Allocator.Temp, MaxMessageSize);
            WriteFloorId(writer);
            writer.WriteValueSafe(_level.Gates.Snapshot());
            _messages.SendNamedMessage(StateMessage, clientId, writer);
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

            foreach (ulong clientId in _networkManager.ConnectedClientsIds)
            {
                if (clientId != NetworkManager.ServerClientId) _messages.SendNamedMessage(ShiftMessage, clientId, writer);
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

            // Built right here, not on the next tick: a shift sent just after this message must find the gates in place
            _runState.FollowHost(runSeed, floor);
            Build(openGates);
        }

        private void OnGateShift(ulong senderId, FastBufferReader reader)
        {
            if (_waitingForHost) return; // the floor state we are waiting for will already include this shift

            reader.ReadValueSafe(out int runSeed);
            reader.ReadValueSafe(out int floor);
            if (runSeed != _builtRunSeed || floor != _builtFloor) return; // not the floor we stand on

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
    }
}
