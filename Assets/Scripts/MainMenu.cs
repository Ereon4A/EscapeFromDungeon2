using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class MainMenu : MonoBehaviour
{
    public Button continueButton; // "Continue" button
    public GameObject mainMenuPanel;
    public GameObject settingsPanel;

    private void Start()
    {
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        Time.timeScale = 1f;

        // Save check:
        // "Continue" is disabled when there is no "SavedFloor" key
        if (continueButton != null)
        {
            continueButton.interactable = PlayerPrefs.HasKey("SavedFloor");
        }
    }

    // "New Game" button
    public void NewGame()
    {
        CaveGenerator.currentFloor = 100;

        // Reset static state for a new run
        PlayerInventory.batteries = 0;
        PlayerInventory.adrenaline = 0;
        PlayerInventory.hasMap = false;

        // Reset the saved data as well
        PlayerPrefs.SetInt("SavedFloor", 100);
        PlayerPrefs.SetInt("SavedBatteries", 0);
        PlayerPrefs.SetInt("SavedAdrenaline", 0);
        PlayerPrefs.SetInt("SavedHasMap", 0);
        PlayerPrefs.Save();

        SceneManager.LoadScene("SampleScene");
    }

    // "Continue" button
    public void ContinueGame()
    {
        CaveGenerator.currentFloor = PlayerPrefs.GetInt("SavedFloor", 100);

        // Load saved items into static state
        PlayerInventory.batteries = PlayerPrefs.GetInt("SavedBatteries", 0);
        PlayerInventory.adrenaline = PlayerPrefs.GetInt("SavedAdrenaline", 0);
        PlayerInventory.hasMap = PlayerPrefs.GetInt("SavedHasMap", 0) == 1;

        SceneManager.LoadScene("SampleScene");
    }

    public void QuitGame()
    {
        Debug.Log("Quitting the game");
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