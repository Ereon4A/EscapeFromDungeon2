using EscapeFromDungeon.Controls;
using EscapeFromDungeon.Run;
using UnityEngine;
using TMPro;
using UnityEngine.UI;
using VContainer;

public class PlayerInventory : MonoBehaviour
{
    // Item counts live in RunState so they survive floor changes
    private RunState _runState;
    private PlayerInputReader _input;

    public bool HasMap => _runState.HasMap;

    [Inject]
    public void Construct(RunState runState, PlayerInputReader input)
    {
        _runState = runState;
        _input = input;
    }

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

        // Flashlight and slider setup
        currentBattery = maxBattery;
        if (flashlight != null) maxIntensity = flashlight.intensity;
        if (batterySlider != null)
        {
            batterySlider.maxValue = maxBattery;
            batterySlider.value = currentBattery;
        }

        UpdateInventoryUI();
        // Another Start may already have shown a message (e.g. the floor name), so keep it
        if (messageText != null && messageTimer <= 0f) messageText.text = "";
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
        if (_runState.HasMap && _input.MapPressed)
        {
            bool isMapActive = mapPanel.activeSelf;
            mapPanel.SetActive(!isMapActive);
        }

        // 3. Adrenaline (Q)
        if (_input.AdrenalinePressed && _runState.TryUseAdrenaline())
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
        if (_input.FlashlightPressed && currentBattery > 0)
        {
            flashlight.enabled = !flashlight.enabled;
        }

        // Recharge (R)
        if (_input.ReloadPressed && currentBattery < maxBattery && _runState.TryUseBattery())
        {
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

    // Called after an adrenaline shot was taken from RunState
    private void UseAdrenaline()
    {
        UpdateInventoryUI();
        ShowMessage("ADRENALINE! Speed increased!");
        if (playerController != null) playerController.ActivateAdrenaline(2f, 5f);
    }

    public void AddItem(string itemType)
    {
        if (itemType == "Map") { _runState.GiveMap(); ShowMessage("You found the dungeon map! ('M' to open)"); }
        else if (itemType == "Battery") { _runState.AddBattery(); ShowMessage("You found a Battery! ('R' to charge the flashlight)"); }
        else if (itemType == "Adrenaline") { _runState.AddAdrenaline(); ShowMessage("You found Adrenaline! ('Q' to use)"); }
        UpdateInventoryUI();
    }

    public void ShowMessage(string msg, float seconds = 3f)
    {
        if (messageText != null) { messageText.text = msg; messageTimer = seconds; }
    }

    private void UpdateInventoryUI()
    {
        if (inventoryText != null)
        {
            string mapStatus = _runState.HasMap ? "Yes" : "No";
            inventoryText.text = $"Batteries: {_runState.Batteries} \nAdrenaline: {_runState.Adrenaline} \nMap: {mapStatus}";
        }
    }
}