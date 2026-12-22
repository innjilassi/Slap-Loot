using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class PauseMenu : MonoBehaviour
{
    [Header("UI")]
    public GameObject pauseMenuUI;
    public Button resumeButton;
    public Button restartButton;

    [Header("Input")]
    public InputActionReference pauseAction;

    [Header("Events")]
    public GameStateEvents gameStateEvents;

    [Header("Settings")]
    public bool canPause = true;

    private bool isPaused = false;

    private void Start()
    {
        // Lock + hide cursor when the scene starts (gameplay is active)
        SetCursorForGameplay();

        // Ensure the pause panel is hidden at start
        if (pauseMenuUI != null)
            pauseMenuUI.SetActive(false);
    }

    private void OnEnable()
    {
        if (pauseAction != null)
        {
            pauseAction.action.Enable();
            pauseAction.action.performed += OnPausePerformed;
        }

        if (resumeButton != null)
            resumeButton.onClick.AddListener(Resume);

        if (restartButton != null)
            restartButton.onClick.AddListener(RestartLevel);
    }

    private void OnDisable()
    {
        if (pauseAction != null)
        {
            pauseAction.action.performed -= OnPausePerformed;
            pauseAction.action.Disable();
        }

        if (resumeButton != null)
            resumeButton.onClick.RemoveListener(Resume);

        if (restartButton != null)
            restartButton.onClick.RemoveListener(RestartLevel);
    }

    private void OnPausePerformed(InputAction.CallbackContext ctx)
    {
        if (!canPause) return;
        if (isPaused) Resume();
        else Pause();
    }

    public void Pause()
    {
        pauseMenuUI.SetActive(true);
        Time.timeScale = 0f;
        isPaused = true;
        AudioListener.pause = true;
        SetCursorForUI();

        gameStateEvents?.RaisePaused();
    }

    public void Resume()
    {
        pauseMenuUI.SetActive(false);
        Time.timeScale = 1f;
        isPaused = false;
        AudioListener.pause = false;
        SetCursorForGameplay();

        gameStateEvents?.RaiseResumed();
    }

    public void RestartLevel()
    {
        Time.timeScale = 1f;
        AudioListener.pause = false;
        isPaused = false;
        SetCursorForGameplay();

        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    public void LoadMainMenu(string sceneName)
    {
        Time.timeScale = 1f;
        AudioListener.pause = false;
        isPaused = false;
        SetCursorForUI();

        SceneManager.LoadScene(sceneName);
    }

    public void QuitGame()
    {
        Time.timeScale = 1f;
        AudioListener.pause = false;

        #if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
        #else
            Application.Quit();
        #endif
    }

    private void SetCursorForUI()
    {
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    private void SetCursorForGameplay()
    {
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    public bool IsPaused => isPaused;
}