using UnityEngine;
using TMPro;
using UnityEngine.UI;

public class PlayerInventory : MonoBehaviour
{
    [Header("Inventory")]
    static public int batteries = 0;
    static public int adrenaline = 0;
    static public bool hasMap = false;

    [Header("UI Elements")]
    public TextMeshProUGUI messageText;
    public TextMeshProUGUI inventoryText;
    public GameObject mapPanel;

    [Header("Flashlight")]
    public Light flashlight; // Flashlight light source
    public Slider batterySlider; // HUD battery slider
    public float maxBattery = 100f; // Maximum charge
    public float currentBattery; // Current charge
    public float drainRate = 2f; // Drain rate (units per second)
    private float maxIntensity; // Initial flashlight intensity

    private float messageTimer = 0f;
    private PlayerController playerController;

    void Start()
    {
        playerController = GetComponent<PlayerController>();

        // Restore items when a saved game exists
        // Missing keys fall back to defaults (0 or false)
        if (PlayerPrefs.HasKey("SavedFloor"))
        {
            batteries = PlayerPrefs.GetInt("SavedBatteries", 0);
            adrenaline = PlayerPrefs.GetInt("SavedAdrenaline", 0);
            hasMap = PlayerPrefs.GetInt("SavedHasMap", 0) == 1;
        }
        else
        {
            // Brand new game with no save at all
            batteries = 0;
            adrenaline = 0;
            hasMap = false;
        }

        // Flashlight and slider setup
        currentBattery = maxBattery;
        if (flashlight != null) maxIntensity = flashlight.intensity;
        if (batterySlider != null)
        {
            batterySlider.maxValue = maxBattery;
            batterySlider.value = currentBattery;
        }

        UpdateInventoryUI();
        if (messageText != null) messageText.text = "";
        if (mapPanel != null) mapPanel.SetActive(false);
    }

    void Update()
    {
        // 1. Message timer
        if (messageTimer > 0)
        {
            messageTimer -= Time.deltaTime;
            if (messageTimer <= 0 && messageText != null) messageText.text = "";
        }

        // 2. Map (M)
        if (hasMap && Input.GetKeyDown(KeyCode.M))
        {
            bool isMapActive = mapPanel.activeSelf;
            mapPanel.SetActive(!isMapActive);
        }

        // 3. Adrenaline (Q)
        if (Input.GetKeyDown(KeyCode.Q) && adrenaline > 0)
        {
            UseAdrenaline();
        }

        // --- Flashlight ---
        HandleFlashlight();
    }

    private void HandleFlashlight()
    {
        if (flashlight == null) return;

        // Toggle (F)
        if (Input.GetKeyDown(KeyCode.F) && currentBattery > 0)
        {
            flashlight.enabled = !flashlight.enabled;
        }

        // Recharge (R)
        if (Input.GetKeyDown(KeyCode.R) && batteries > 0 && currentBattery < maxBattery)
        {
            batteries--;
            currentBattery = maxBattery;
            flashlight.enabled = true; // Turn on after replacing the battery
            ShowMessage("Flashlight charged!");
            UpdateInventoryUI();
        }

        // Gradual drain
        if (flashlight.enabled && currentBattery > 0)
        {
            currentBattery -= drainRate * Time.deltaTime; // Drain charge

            if (currentBattery <= 0)
            {
                currentBattery = 0;
                flashlight.enabled = false; // Turn off when empty
            }

            // Update the slider
            if (batterySlider != null) batterySlider.value = currentBattery;

            // Below 30% charge the flashlight starts to dim
            if (currentBattery < (maxBattery * 0.3f))
            {
                // Smoothly reduce intensity from maxIntensity towards 0.1
                flashlight.intensity = Mathf.Lerp(0.1f, maxIntensity, currentBattery / (maxBattery * 0.3f));
            }
            else
            {
                flashlight.intensity = maxIntensity; // Normal intensity
            }
        }
    }

    private void UseAdrenaline()
    {
        adrenaline--;
        UpdateInventoryUI();
        ShowMessage("ADRENALINE! Speed increased!");
        if (playerController != null) playerController.ActivateAdrenaline(2f, 5f);
    }

    public void AddItem(string itemType)
    {
        if (itemType == "Map") { hasMap = true; ShowMessage("You found the dungeon map! ('M' to open)"); }
        else if (itemType == "Battery") { batteries++; ShowMessage("You found a Battery! ('R' to charge the flashlight)"); }
        else if (itemType == "Adrenaline") { adrenaline++; ShowMessage("You found Adrenaline! ('Q' to use)"); }
        UpdateInventoryUI();
    }

    private void ShowMessage(string msg)
    {
        if (messageText != null) { messageText.text = msg; messageTimer = 3f; }
    }

    private void UpdateInventoryUI()
    {
        if (inventoryText != null)
        {
            string mapStatus = hasMap ? "Yes" : "No";
            inventoryText.text = $"Batteries: {batteries} \nAdrenaline: {adrenaline} \nMap: {mapStatus}";
        }
    }
}