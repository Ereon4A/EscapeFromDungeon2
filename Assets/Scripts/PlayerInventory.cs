using UnityEngine;
using TMPro;
using UnityEngine.UI; // Обов'язково додаємо для роботи зі Слайдером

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
    public Light flashlight; // Посилання на сам прожектор
    public Slider batterySlider; // Повзунок заряду на екрані
    public float maxBattery = 100f; // Максимальний заряд
    public float currentBattery; // Поточний заряд
    public float drainRate = 2f; // Швидкість розряджання (одиниць за секунду)
    private float maxIntensity; // Збережемо початкову яскравість ліхтарика

    private float messageTimer = 0f;
    private PlayerController playerController;

    void Start()
    {
        playerController = GetComponent<PlayerController>();

        // ОНОВЛЕНО: Якщо ми завантажили збережену гру, відновлюємо предмети
        // Якщо ключів немає (нова гра), PlayerPrefs автоматично поверне значення за замовчуванням (0 або false)
        if (PlayerPrefs.HasKey("SavedFloor"))
        {
            batteries = PlayerPrefs.GetInt("SavedBatteries", 0);
            adrenaline = PlayerPrefs.GetInt("SavedAdrenaline", 0);
            hasMap = PlayerPrefs.GetInt("SavedHasMap", 0) == 1;
        }
        else
        {
            // Якщо це зовсім нова гра і збережень немає взагалі
            batteries = 0;
            adrenaline = 0;
            hasMap = false;
        }

        // Далі твій старий код налаштування ліхтарика, слайдерів тощо...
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
        // 1. Таймер повідомлень
        if (messageTimer > 0)
        {
            messageTimer -= Time.deltaTime;
            if (messageTimer <= 0 && messageText != null) messageText.text = "";
        }

        // 2. Логіка Карти (M)
        if (hasMap && Input.GetKeyDown(KeyCode.M))
        {
            bool isMapActive = mapPanel.activeSelf;
            mapPanel.SetActive(!isMapActive);
        }

        // 3. Логіка Адреналіну (Q)
        if (Input.GetKeyDown(KeyCode.Q) && adrenaline > 0)
        {
            UseAdrenaline();
        }

        // --- ЛОГІКА ЛІХТАРИКА ---
        HandleFlashlight();
    }

    private void HandleFlashlight()
    {
        if (flashlight == null) return;

        // Вмикання / Вимикання (F)
        if (Input.GetKeyDown(KeyCode.F) && currentBattery > 0)
        {
            flashlight.enabled = !flashlight.enabled;
        }

        // Перезарядка (R)
        if (Input.GetKeyDown(KeyCode.R) && batteries > 0 && currentBattery < maxBattery)
        {
            batteries--;
            currentBattery = maxBattery;
            flashlight.enabled = true; // Примусово вмикаємо після заміни батарейки
            ShowMessage("Flashlight charged!");
            UpdateInventoryUI();
        }

        // Поступове розряджання
        if (flashlight.enabled && currentBattery > 0)
        {
            currentBattery -= drainRate * Time.deltaTime; // Віднімаємо заряд

            if (currentBattery <= 0)
            {
                currentBattery = 0;
                flashlight.enabled = false; // Вимикаємо, коли сіла
            }

            // Оновлюємо повзунок
            if (batterySlider != null) batterySlider.value = currentBattery;

            // Фішка хоррорів: коли заряду менше 30%, ліхтарик починає тьмяніти
            if (currentBattery < (maxBattery * 0.3f))
            {
                // Плавно зменшуємо яскравість від maxIntensity до 0
                flashlight.intensity = Mathf.Lerp(0.1f, maxIntensity, currentBattery / (maxBattery * 0.3f));
            }
            else
            {
                flashlight.intensity = maxIntensity; // Нормальна яскравість
            }
        }
    }

    // Твої старі методи UseAdrenaline, AddItem, ShowMessage, UpdateInventoryUI залишаються без змін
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