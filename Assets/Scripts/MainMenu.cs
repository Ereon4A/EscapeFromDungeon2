using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI; // Обов'язково додаємо для роботи з компонентом Button

public class MainMenu : MonoBehaviour
{
    public Button continueButton; // Посилання на кнопку "Продовжити"
    public GameObject mainMenuPanel;
    public GameObject settingsPanel;

    private void Start()
    {
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        Time.timeScale = 1f;

        // ПЕРЕВІРКА ЗБЕРЕЖЕННЯ:
        // Якщо в пам'яті ще немає ключа "SavedFloor", то кнопку "Продовжити" не можна натиснути
        if (continueButton != null)
        {
            continueButton.interactable = PlayerPrefs.HasKey("SavedFloor");
        }
    }

    // Метод для кнопки "НОВА ГРА"
    public void NewGame()
    {
        CaveGenerator.currentFloor = 100;

        // Жорстко обнуляємо статичні змінні для нового забігу:
        PlayerInventory.batteries = 0;
        PlayerInventory.adrenaline = 0;
        PlayerInventory.hasMap = false;

        // Очищаємо також фізичне збереження на диску
        PlayerPrefs.SetInt("SavedFloor", 100);
        PlayerPrefs.SetInt("SavedBatteries", 0);
        PlayerPrefs.SetInt("SavedAdrenaline", 0);
        PlayerPrefs.SetInt("SavedHasMap", 0);
        PlayerPrefs.Save();

        SceneManager.LoadScene("SampleScene");
    }

    // Метод для кнопки "ПРОДОВЖИТИ"
    public void ContinueGame()
    {
        CaveGenerator.currentFloor = PlayerPrefs.GetInt("SavedFloor", 100);

        // Завантажуємо предмети з диску і записуємо в статичні змінні
        PlayerInventory.batteries = PlayerPrefs.GetInt("SavedBatteries", 0);
        PlayerInventory.adrenaline = PlayerPrefs.GetInt("SavedAdrenaline", 0);
        PlayerInventory.hasMap = PlayerPrefs.GetInt("SavedHasMap", 0) == 1;

        SceneManager.LoadScene("SampleScene");
    }

    public void QuitGame()
    {
        Debug.Log("Виходимо з гри!");
        Application.Quit();

        #if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
        #endif
    }

    public void OpenSettings()
    {
        mainMenuPanel.SetActive(false);
        settingsPanel.SetActive(true);
    }

    public void CloseSettings()
    {
        mainMenuPanel.SetActive(true);
        settingsPanel.SetActive(false);
    }
}