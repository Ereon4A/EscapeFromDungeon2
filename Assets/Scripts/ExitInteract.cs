using EscapeFromDungeon.Run;
using UnityEngine;
using VContainer;

public class ExitInteract : MonoBehaviour
{
    private IGameFlow _gameFlow;

    [Inject]
    public void Construct(IGameFlow gameFlow)
    {
        _gameFlow = gameFlow;
    }

    // Called when something enters the exit trigger
    void OnTriggerEnter(Collider other)
    {
        // Only the player can use the exit
        if (other.CompareTag("Player"))
        {
            _gameFlow.ReachExit();
        }
    }
}
