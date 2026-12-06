using EscapeFromDungeon.Run;
using EscapeFromDungeon.Saving;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using VContainer;

public class MainMenu : MonoBehaviour
{
    public Button continueButton; // "Continue" button
    public GameObject mainMenuPanel;
    public GameObject settingsPanel;

    private RunState _runState;
    private ISaveService _saveService;
    private IRunSeedProvider _seedProvider;

    [Inject]
    public void Construct(RunState runState, ISaveService saveService, IRunSeedProvider seedProvider)
    {
        _runState = runState;
        _saveService = saveService;
        _seedProvider = seedProvider;
    }

    private void Start()
    {
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        Time.timeScale = 1f;

        // "Continue" is disabled when there is no saved run
        if (continueButton != null)
        {
            continueButton.interactable = _saveService.HasSave;
        }
    }

    // "New Game" button
    public void NewGame()
    {
        // Start a fresh run and overwrite the old save
        _runState.StartNewRun(_seedProvider.NextRunSeed());
        _saveService.Save(_runState);

        SceneManager.LoadScene("SampleScene");
    }

    // "Continue" button
    public void ContinueGame()
    {
        if (!_saveService.TryLoad(_runState))
        {
            _runState.StartNewRun(_seedProvider.NextRunSeed());
        }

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