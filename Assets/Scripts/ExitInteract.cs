using EscapeFromDungeon.Players;
using EscapeFromDungeon.Run;
using Unity.Netcode;
using UnityEngine;
using VContainer;

/// <summary>
/// The way to the next floor. Opens only when every player stands at it; until then everyone sees how many do.
/// Every machine counts for its own HUD, but only the host moves the team on.
/// </summary>
public class ExitInteract : MonoBehaviour
{
    // Changing the floor can be refused while someone is still loading in, so ask again, but not every frame
    private const float RetryInterval = 1f;

    [Tooltip("How close to the exit a player has to stand, in meters.")]
    [SerializeField, Min(0.5f)] private float _radius = 1.5f;

    private IGameFlow _gameFlow;
    private PlayerRegistry _players;
    private PlayerHud _hud;
    private NetworkManager _networkManager;
    private float _nextTryTime;

    [Inject]
    public void Construct(IGameFlow gameFlow, PlayerRegistry players, PlayerHud hud, NetworkManager networkManager)
    {
        _gameFlow = gameFlow;
        _players = players;
        _hud = hud;
        _networkManager = networkManager;
    }

    // Measured instead of using a trigger: triggers do not fire while the host has the game paused
    void Update()
    {
        // Counts connected players, not spawned ones, so nobody who is still loading is left out
        int needed = _networkManager.ConnectedClientsIds.Count;
        int here = CountPlayersHere();

        _hud.ShowStatus(here > 0 && here < needed ? $"At the exit: {here}/{needed}" : "");

        if (needed == 0 || here < needed || Time.unscaledTime < _nextTryTime) return;

        _nextTryTime = Time.unscaledTime + RetryInterval;
        _gameFlow.ReachExit();
    }

    private int CountPlayersHere()
    {
        int count = 0;
        foreach (PlayerAvatar player in _players.All)
        {
            Vector3 offset = player.transform.position - transform.position;
            offset.y = 0f;
            if (offset.sqrMagnitude <= _radius * _radius) count++;
        }

        return count;
    }
}
