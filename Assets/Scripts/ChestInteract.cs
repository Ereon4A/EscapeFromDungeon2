using EscapeFromDungeon.Controls;
using UnityEngine;
using VContainer;

/// <summary>
/// A chest on this machine: asks to be opened when the local player presses Interact next to it,
/// and shows itself open once the host has agreed.
/// </summary>
public class ChestInteract : MonoBehaviour
{
    [Header("Chest Visuals")]
    public GameObject closedModel;
    public GameObject openModel;

    private PlayerInputReader _input;
    private PlayerInventory nearbyInventory; // Set while the local player is inside the chest trigger

    /// <summary>Number of the chest on this floor; the same on every machine.</summary>
    public int Index { get; set; }

    public bool IsOpen { get; private set; }

    [Inject]
    public void Construct(PlayerInputReader input)
    {
        _input = input;
    }

    void Update()
    {
        if (nearbyInventory != null && !IsOpen && _input.InteractPressed)
        {
            nearbyInventory.AskToOpenChest(Index);
        }
    }

    // Only the player at this computer has the "Player" tag
    void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            nearbyInventory = other.GetComponentInParent<PlayerInventory>();
        }
    }

    void OnTriggerExit(Collider other)
    {
        if (other.CompareTag("Player") && other.GetComponentInParent<PlayerInventory>() == nearbyInventory)
        {
            nearbyInventory = null;
        }
    }

    /// <summary>Shows the chest open. Silent for chests that were opened before this player joined.</summary>
    public void Open(bool silent = false)
    {
        if (IsOpen) return;
        IsOpen = true;

        if (closedModel != null) closedModel.SetActive(false);
        if (openModel != null) openModel.SetActive(true);

        AudioSource chestAudio = GetComponent<AudioSource>();
        if (chestAudio != null && !silent) chestAudio.Play();

        nearbyInventory = null;
        GetComponent<Collider>().enabled = false;
    }
}
