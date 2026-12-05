using EscapeFromDungeon.Controls;
using UnityEngine;
using VContainer;

public class ChestInteract : MonoBehaviour
{
    [Header("Chest Visuals")]
    public GameObject closedModel;
    public GameObject openModel;

    private bool isOpened = false;
    private PlayerInputReader _input;

    [Inject]
    public void Construct(PlayerInputReader input)
    {
        _input = input;
    }

    private PlayerInventory nearbyInventory; // Inventory of the player inside the chest trigger

    void Update()
    {
        // Player is near, chest is still closed and Interact (E) was pressed
        if (nearbyInventory != null && !isOpened && _input.InteractPressed)
        {
            OpenChest();
        }
    }

    // Player enters the chest trigger
    void OnTriggerEnter(Collider other)
    {
        // The player object must have the "Player" tag
        if (other.CompareTag("Player"))
        {
            nearbyInventory = other.GetComponentInParent<PlayerInventory>();
        }
    }

    // Player leaves the chest trigger
    void OnTriggerExit(Collider other)
    {
        if (other.CompareTag("Player") && other.GetComponentInParent<PlayerInventory>() == nearbyInventory)
        {
            nearbyInventory = null;
        }
    }

    // Opens the chest and gives loot
    void OpenChest()
    {
        isOpened = true;

        if (closedModel != null) closedModel.SetActive(false);
        if (openModel != null) openModel.SetActive(true);

        AudioSource chestAudio = GetComponent<AudioSource>();
        if (chestAudio != null) chestAudio.Play();

        // --- Loot ---
        // Loot goes to the player who opened the chest
        PlayerInventory inventory = nearbyInventory;
        if (inventory != null)
        {
            // Loot roll:
            // 30% chance of the map if the player does not have it yet,
            // 40% battery, otherwise adrenaline.
            int rand = Random.Range(0, 100);

            if (!inventory.HasMap && rand < 30)
            {
                inventory.AddItem("Map");
            }
            else if (rand >= 30 && rand < 70)
            {
                inventory.AddItem("Battery");
            }
            else
            {
                inventory.AddItem("Adrenaline");
            }
        }

        nearbyInventory = null;
        GetComponent<Collider>().enabled = false;
    }
}