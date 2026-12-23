using EscapeFromDungeon.Networking;
using EscapeFromDungeon.Run;
using EscapeFromDungeon.Saving;
using UnityEngine;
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
    private NetworkSession _session;

    [Inject]
    public void Construct(RunState runState, ISaveService saveService, IRunSeedProvider seedProvider,
        NetworkSession session)
    {
        _runState = runState;
        _saveService = saveService;
        _seedProvider = seedProvider;
        _session = session;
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
        if (!TryHost()) return; // before touching the save, so a failed start loses nothing

        // Start a fresh run and overwrite the old save
        _runState.StartNewRun(_seedProvider.NextRunSeed());
        _saveService.Save(_runState);

        _session.LoadScene(NetworkSession.GameScene);
    }

    // "Continue" button
    public void ContinueGame()
    {
        if (!TryHost()) return;

        if (!_saveService.TryLoad(_runState))
        {
            _runState.StartNewRun(_seedProvider.NextRunSeed());
        }

        _session.LoadScene(NetworkSession.GameScene);
    }

    // Every run is hosted; solo play is a host nobody has joined
    private bool TryHost() => !_session.IsActive && _session.StartHost();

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

#if UNITY_EDITOR || DEVELOPMENT_BUILD
    // Temporary controls for testing two players on one computer, until the lobby menu exists
    private void OnGUI()
    {
        float scale = Screen.height / 720f;
        GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1f));
        GUILayout.BeginArea(new Rect(10f, 10f, 360f, 110f));

        if (_session.IsActive)
        {
            GUILayout.Label("Connecting...");
            if (GUILayout.Button("Cancel", GUILayout.Width(160f))) _session.Leave();
        }
        else if (GUILayout.Button("Join localhost (test)", GUILayout.Width(160f)))
        {
            _session.JoinLocalhost();
        }

        GUILayout.Label(_session.LastError);
        GUILayout.EndArea();
    }
#endif
}