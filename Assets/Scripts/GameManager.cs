using EscapeFromDungeon.Controls;
using EscapeFromDungeon.Networking;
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
    private bool isRunOver = false; // Set once the floor or the run has ended; ignores repeated calls

    private RunState _runState;
    private ISaveService _saveService;
    private PlayerInputReader _input;
    private IRunSeedProvider _seedProvider;
    private NetworkSession _session;
    private RunEndSync _runEnd;

    [Inject]
    public void Construct(RunState runState, ISaveService saveService, PlayerInputReader input,
        IRunSeedProvider seedProvider, NetworkSession session, RunEndSync runEnd)
    {
        _runState = runState;
        _saveService = saveService;
        _input = input;
        _seedProvider = seedProvider;
        _session = session;
        _runEnd = runEnd;
    }

    private void Start()
    {
        Time.timeScale = 1f;
        if (gameOverPanel != null) gameOverPanel.SetActive(false);
        if (pausePanel != null) pausePanel.SetActive(false);
        if (victoryPanel != null) victoryPanel.SetActive(false); // Hide victory on start

        _runEnd.Victory += OnTeamEscaped;
    }

    private void OnDestroy()
    {
        if (_runEnd != null) _runEnd.Victory -= OnTeamEscaped;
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

        // Every frame, because someone may join or leave while the menu is open
        if (isPaused && !isRunOver) ApplyPauseTimeScale();
    }

    public void ReachExit()
    {
        if (isRunOver || _session.IsRemoteClient) return; // only the host moves the team on

        // The load can be refused while someone is still loading in; then nothing changes and the exit can be used again
        bool isLastFloor = _runState.CurrentFloor <= 1;
        if (!isLastFloor && !_session.LoadScene(SceneManager.GetActiveScene().name)) return;

        isRunOver = true; // loading takes a few frames, and the exit may be touched again meanwhile
        _runState.DescendFloor();

        if (isLastFloor) Victory();
        else _saveService.Save(_runState);
    }

    // Called on the host when floor 0 is reached
    private void Victory()
    {
        ShowVictory();
        _runEnd.AnnounceVictory();

        // Game completed: clear the save (next run starts at floor 100)
        _runState.StartNewRun(_seedProvider.NextRunSeed());
        _saveService.Clear();
    }

    // Called on clients; the run and its save belong to the host
    private void OnTeamEscaped()
    {
        if (isRunOver) return;
        isRunOver = true;
        ShowVictory();
    }

    private void ShowVictory()
    {
        Time.timeScale = 0f; // Freeze the game (enemies stop)
        if (victoryPanel != null) victoryPanel.SetActive(true); // Show the victory screen

        // Unlock the cursor
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    public void PauseGame()
    {
        isPaused = true;
        _input.IsBlocked = true;
        ApplyPauseTimeScale();
        if (pausePanel != null) pausePanel.SetActive(true);
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    // Time only stops when playing alone. In co-op a stopped host would also stop seeing the others move,
    // and would then refuse to open chests for them because they seem to be far away.
    private void ApplyPauseTimeScale() => Time.timeScale = _session.IsAlone ? 0f : 1f;

    public void ResumeGame()
    {
        isPaused = false;
        _input.IsBlocked = false;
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

        if (_session.IsRemoteClient) return; // the run and its save belong to the host
        _runState.StartNewRun(_seedProvider.NextRunSeed());
        _saveService.Clear();
    }

    public void RestartGame()
    {
        if (!_session.LoadScene(SceneManager.GetActiveScene().name)) return; // only the host can restart

        _runState.StartNewRun(_seedProvider.NextRunSeed());
        _saveService.Clear();
        Time.timeScale = 1f;
        if (UnityEngine.EventSystems.EventSystem.current != null)
            UnityEngine.EventSystems.EventSystem.current.enabled = false;
    }

    public void LoadMainMenu()
    {
        Time.timeScale = 1f;
        if (UnityEngine.EventSystems.EventSystem.current != null)
            UnityEngine.EventSystems.EventSystem.current.enabled = false;
        _session.Leave();
        SceneManager.LoadScene(NetworkSession.MenuScene);
    }
}
