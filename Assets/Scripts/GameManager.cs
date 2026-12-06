using EscapeFromDungeon.Controls;
using EscapeFromDungeon.Run;
using EscapeFromDungeon.Saving;
using UnityEngine;
using UnityEngine.SceneManagement;
using VContainer;

public class GameManager : MonoBehaviour, IGameFlow
{
    [Header("UI Elements")]
    public GameObject gameOverPanel;
    public GameObject pausePanel;
    public GameObject victoryPanel; // Victory panel

    private bool isPaused = false;
    private bool isRunOver = false; // Set on game over or victory; ignores repeated calls

    private RunState _runState;
    private ISaveService _saveService;
    private PlayerInputReader _input;
    private IRunSeedProvider _seedProvider;

    [Inject]
    public void Construct(RunState runState, ISaveService saveService, PlayerInputReader input,
        IRunSeedProvider seedProvider)
    {
        _runState = runState;
        _saveService = saveService;
        _input = input;
        _seedProvider = seedProvider;
    }

    private void Start()
    {
        Time.timeScale = 1f;
        if (gameOverPanel != null) gameOverPanel.SetActive(false);
        if (pausePanel != null) pausePanel.SetActive(false);
        if (victoryPanel != null) victoryPanel.SetActive(false); // Hide victory on start
    }

    private void Update()
    {
        if (_input.PausePressed)
        {
            // No pause after game over or victory
            bool isGameOver = gameOverPanel != null && gameOverPanel.activeSelf;
            bool isVictory = victoryPanel != null && victoryPanel.activeSelf;

            if (!isGameOver && !isVictory)
            {
                if (isPaused) ResumeGame();
                else PauseGame();
            }
        }
    }

    public void ReachExit()
    {
        if (isRunOver) return;

        _runState.DescendFloor();

        if (_runState.HasEscaped)
        {
            Victory();
            return;
        }

        // Save progress and load the next floor
        _saveService.Save(_runState);
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    // Called when floor 0 is reached
    private void Victory()
    {
        isRunOver = true;
        Time.timeScale = 0f; // Freeze the game (enemies stop)
        if (victoryPanel != null) victoryPanel.SetActive(true); // Show the victory screen

        // Unlock the cursor
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        // Game completed: clear the save (next run starts at floor 100)
        _runState.StartNewRun(_seedProvider.NextRunSeed());
        _saveService.Clear();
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
        // Several enemies (or players, later) can trigger this in the same frame
        if (isRunOver) return;
        isRunOver = true;

        Time.timeScale = 0f;
        if (gameOverPanel != null) gameOverPanel.SetActive(true);
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        _runState.StartNewRun(_seedProvider.NextRunSeed());
        _saveService.Clear();
    }

    public void RestartGame()
    {
        _runState.StartNewRun(_seedProvider.NextRunSeed());
        _saveService.Clear();
        Time.timeScale = 1f;
        if (UnityEngine.EventSystems.EventSystem.current != null)
            UnityEngine.EventSystems.EventSystem.current.enabled = false;
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    public void LoadMainMenu()
    {
        Time.timeScale = 1f;
        if (UnityEngine.EventSystems.EventSystem.current != null)
            UnityEngine.EventSystems.EventSystem.current.enabled = false;
        SceneManager.LoadScene("MainMenu");
    }
}
