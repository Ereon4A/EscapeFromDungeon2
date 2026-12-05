using UnityEngine;

public class ChestInteract : MonoBehaviour
{
    [Header("Chest Visuals")]
    public GameObject closedModel;
    public GameObject openModel;

    private bool isOpened = false;
    private bool isPlayerNear = false; // Is the player inside the chest trigger?

    void Update()
    {
        // Player is near, chest is still closed and E was pressed
        if (isPlayerNear && !isOpened && Input.GetKeyDown(KeyCode.E))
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
            isPlayerNear = true;
        }
    }

    // Player leaves the chest trigger
    void OnTriggerExit(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            isPlayerNear = false;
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
        // Find the player's inventory
        PlayerInventory inventory = FindFirstObjectByType<PlayerInventory>();
        if (inventory != null)
        {
            // Loot roll:
            // 30% chance of the map if the player does not have it yet,
            // 40% battery, otherwise adrenaline.
            int rand = Random.Range(0, 100);

            if (!PlayerInventory.hasMap && rand < 30)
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

        isPlayerNear = false;
        GetComponent<Collider>().enabled = false;
    }
}