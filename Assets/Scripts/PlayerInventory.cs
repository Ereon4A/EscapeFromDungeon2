using EscapeFromDungeon.Controls;
using EscapeFromDungeon.Players;
using EscapeFromDungeon.Run;
using EscapeFromDungeon.World;
using Unity.Netcode;
using UnityEngine;
using VContainer;

/// <summary>
/// Items and flashlight of one player. The host owns the items: this player asks to open a chest or use
/// an item, the host decides and answers. The flashlight and its charge belong to the player's own machine.
/// </summary>
public class PlayerInventory : NetworkBehaviour
{
    // Written by the host, visible only to the player who carries the items
    private readonly NetworkVariable<ItemsSnapshot> _items =
        new NetworkVariable<ItemsSnapshot>(readPerm: NetworkVariableReadPermission.Owner);

    private RunState _runState; // used only on the host
    private ChestDirector _chests; // used only on the host
    private PlayerInputReader _input;
    private PlayerHud _hud;
    private bool _isUsingItem; // asked the host to use an item and waiting for the answer

    [Inject]
    public void Construct(RunState runState, ChestDirector chests, PlayerInputReader input, PlayerHud hud)
    {
        _runState = runState;
        _chests = chests;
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

    // The host's copy survives floor changes, unlike this object
    private PlayerItems HostSideItems => _runState.ItemsOf(OwnerClientId);

    public override void OnNetworkSpawn()
    {
        _items.OnValueChanged += OnItemsChanged;
        if (IsServer) PublishItems();
    }

    public override void OnNetworkDespawn()
    {
        _items.OnValueChanged -= OnItemsChanged;
    }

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
        if (_items.Value.HasMap && _input.MapPressed)
        {
            _hud.ToggleMap();
        }

        // 2. Adrenaline (Q)
        if (_input.AdrenalinePressed && _items.Value.Adrenaline > 0)
        {
            AskToUse(ItemKind.Adrenaline);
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
        if (_input.ReloadPressed && currentBattery < maxBattery && _items.Value.Batteries > 0)
        {
            AskToUse(ItemKind.Battery);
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

    // ---- Asking the host ----

    public void AskToOpenChest(int chest) => OpenChestRpc(chest);

    private void AskToUse(ItemKind item)
    {
        if (_isUsingItem) return; // a second press must not use up a second item

        _isUsingItem = true;
        UseItemRpc(item);
    }

    // ---- On the host ----

    [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Owner)]
    private void OpenChestRpc(int chest)
    {
        if (!_chests.TryOpen(chest, transform.position, HostSideItems.HasMap, out ItemKind loot)) return;

        HostSideItems.Add(loot);
        PublishItems();
        ItemFoundRpc(loot);
    }

    [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Owner)]
    private void UseItemRpc(ItemKind item)
    {
        bool used = HostSideItems.TryUse(item);
        PublishItems();
        ItemUsedRpc(item, used);
    }

    private void PublishItems() => _items.Value = new ItemsSnapshot(HostSideItems);

    // ---- Answers, on the machine of the player who asked ----

    [Rpc(SendTo.Owner, InvokePermission = RpcInvokePermission.Server)]
    private void ItemFoundRpc(ItemKind item)
    {
        switch (item)
        {
            case ItemKind.Map: _hud.ShowMessage("You found the dungeon map! ('M' to open)"); break;
            case ItemKind.Battery: _hud.ShowMessage("You found a Battery! ('R' to charge the flashlight)"); break;
            case ItemKind.Adrenaline: _hud.ShowMessage("You found Adrenaline! ('Q' to use)"); break;
        }
    }

    [Rpc(SendTo.Owner, InvokePermission = RpcInvokePermission.Server)]
    private void ItemUsedRpc(ItemKind item, bool used)
    {
        _isUsingItem = false;
        if (!used) return;

        if (item == ItemKind.Battery)
        {
            currentBattery = maxBattery;
            flashlight.enabled = true; // Turn on after replacing the battery
            _hud.ShowBattery(currentBattery, maxBattery);
            _hud.ShowMessage("Flashlight charged!");
        }
        else if (item == ItemKind.Adrenaline)
        {
            _hud.ShowMessage("ADRENALINE! Speed increased!");
            playerController.ActivateAdrenaline(2f, 5f);
        }
    }

    private void OnItemsChanged(ItemsSnapshot before, ItemsSnapshot now)
    {
        if (IsOwner) UpdateInventoryUI();
    }

    public bool IsFlashlightOn => flashlight != null && flashlight.enabled;

    /// <summary>Shows another player's flashlight; their own machine handles its battery.</summary>
    public void ShowFlashlight(bool on)
    {
        if (flashlight != null) flashlight.enabled = on;
    }

    private void UpdateInventoryUI() =>
        _hud.ShowItems(_items.Value.Batteries, _items.Value.Adrenaline, _items.Value.HasMap);
}
