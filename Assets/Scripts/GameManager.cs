using UnityEngine;
using UnityEngine.SceneManagement;

public class GameManager : MonoBehaviour
{
    public static GameManager Instance;

    [Header("UI Елементи")]
    public GameObject gameOverPanel;
    public GameObject pausePanel;
    public GameObject victoryPanel; // НОВЕ: Панель перемоги

    private bool isPaused = false;

    private void Awake()
    {
        if (Instance == null)
            Instance = this;
        else
            Destroy(gameObject);
    }

    private void Start()
    {
        Time.timeScale = 1f;
        if (gameOverPanel != null) gameOverPanel.SetActive(false);
        if (pausePanel != null) pausePanel.SetActive(false);
        if (victoryPanel != null) victoryPanel.SetActive(false); // Ховаємо перемогу на старті
    }

    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            // Блокуємо паузу, якщо гравець мертвий або ВЖЕ переміг
            bool isGameOver = gameOverPanel != null && gameOverPanel.activeSelf;
            bool isVictory = victoryPanel != null && victoryPanel.activeSelf;

            if (!isGameOver && !isVictory)
            {
                if (isPaused) ResumeGame();
                else PauseGame();
            }
        }
    }

    // НОВИЙ МЕТОД: Викликається при досягненні 0 поверху
    public void Victory()
    {
        Time.timeScale = 0f; // Зупиняємо гри (зомбі завмирає)
        if (victoryPanel != null) victoryPanel.SetActive(true); // Показуємо зелений екран

        // Звільняємо мишку
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        // Очищаємо збереження, бо гру пройдено! (Наступна гра почнеться знову зі 100 поверху)
        PlayerPrefs.DeleteAll();
    }

    public void PauseGame()
    {
        isPaused = true;
        Time.timeScale = 0f;
        if (pausePanel != null) pausePanel.SetActive(true);
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    public void ResumeGame()
    {
        isPaused = false;
        Time.timeScale = 1f;
        if (pausePanel != null) pausePanel.SetActive(false);
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    public void GameOver()
    {
        Time.timeScale = 0f;
        if (gameOverPanel != null) gameOverPanel.SetActive(true);
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        PlayerInventory.batteries = 0;
        PlayerInventory.adrenaline = 0;
        PlayerInventory.hasMap = false;
        PlayerPrefs.DeleteAll();
    }

    public void RestartGame()
    {
        CaveGenerator.currentFloor = 100;
        Time.timeScale = 1f;
        if (UnityEngine.EventSystems.EventSystem.current != null)
            UnityEngine.EventSystems.EventSystem.current.enabled = false;
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        PlayerInventory.batteries = 0;
        PlayerInventory.adrenaline = 0;
        PlayerInventory.hasMap = false;
        PlayerPrefs.DeleteAll();
    }

    public void LoadMainMenu()
    {
        Time.timeScale = 1f;
        if (UnityEngine.EventSystems.EventSystem.current != null)
            UnityEngine.EventSystems.EventSystem.current.enabled = false;
        SceneManager.LoadScene("MainMenu");
    }

    public void SaveGameProgress()
    {
        PlayerPrefs.SetInt("SavedFloor", CaveGenerator.currentFloor);
        PlayerInventory inventory = FindFirstObjectByType<PlayerInventory>();
        if (inventory != null)
        {
            PlayerPrefs.SetInt("SavedBatteries", PlayerInventory.batteries);
            PlayerPrefs.SetInt("SavedAdrenaline", PlayerInventory.adrenaline);
            PlayerPrefs.SetInt("SavedHasMap", PlayerInventory.hasMap ? 1 : 0);
        }
        PlayerPrefs.Save();
    }
}