using EscapeFromDungeon.Controls;
using EscapeFromDungeon.Run;
using EscapeFromDungeon.Players;
using UnityEngine;
using VContainer;

public class PlayerInventory : MonoBehaviour
{
    // Item counts live in RunState so they survive floor changes
    private RunState _runState;
    private PlayerInputReader _input;
    private PlayerHud _hud;

    public bool HasMap => _runState.HasMap;

    [Inject]
    public void Construct(RunState runState, PlayerInputReader input, PlayerHud hud)
    {
        _runState = runState;
        _input = input;
        _hud = hud;
    }

    [Header("Flashlight")]
    public Light flashlight; // Flashlight light source
    public float maxBattery = 100f; // Maximum charge
    public float currentBattery; // Current charge
    public float drainRate = 2f; // Drain rate (units per second)
    private float maxIntensity; // Initial flashlight intensity

    private PlayerController playerController;

    void Start()
    {
        playerController = GetComponent<PlayerController>();

        // Flashlight and slider setup
        currentBattery = maxBattery;
        if (flashlight != null) maxIntensity = flashlight.intensity;
        _hud.ShowBattery(currentBattery, maxBattery);
        UpdateInventoryUI();
    }

    void Update()
    {
        // 1. Map (M)
        if (_runState.HasMap && _input.MapPressed)
        {
            _hud.ToggleMap();
        }

        // 2. Adrenaline (Q)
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
            _hud.ShowMessage("Flashlight charged!");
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
            _hud.ShowBattery(currentBattery, maxBattery);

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
        _hud.ShowMessage("ADRENALINE! Speed increased!");
        if (playerController != null) playerController.ActivateAdrenaline(2f, 5f);
    }

    public void AddItem(string itemType)
    {
        if (itemType == "Map") { _runState.GiveMap(); _hud.ShowMessage("You found the dungeon map! ('M' to open)"); }
        else if (itemType == "Battery") { _runState.AddBattery(); _hud.ShowMessage("You found a Battery! ('R' to charge the flashlight)"); }
        else if (itemType == "Adrenaline") { _runState.AddAdrenaline(); _hud.ShowMessage("You found Adrenaline! ('Q' to use)"); }
        UpdateInventoryUI();
    }

    public bool IsFlashlightOn => flashlight != null && flashlight.enabled;

    /// <summary>Shows another player's flashlight; their own machine handles its battery.</summary>
    public void ShowFlashlight(bool on)
    {
        if (flashlight != null) flashlight.enabled = on;
    }

    private void UpdateInventoryUI() => _hud.ShowItems(_runState.Batteries, _runState.Adrenaline, _runState.HasMap);
}
