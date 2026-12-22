using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class SimpleTimer : MonoBehaviour
{
    [Header("UI")]
    public TextMeshProUGUI timerText;          // Legacy UI Text
    // public TMP_Text timerText;   // Use this instead if using TextMeshPro
    public Button restartButton;

    [Header("Settings")]
    public float startTime = 60f;   // Counts DOWN from this to 0

    private float _time;
    private bool _running = true;

    private void Start()
    {
        _time = startTime;
        UpdateUI();
    }

    private void OnEnable()
    {
        if (restartButton != null)
            restartButton.onClick.AddListener(RestartLevel);
    }

    private void OnDisable()
    {
        if (restartButton != null)
            restartButton.onClick.RemoveListener(RestartLevel);
    }

    private void Update()
    {
        if (!_running) return;

        _time -= Time.deltaTime;

        if (_time <= 0f)
        {
            _time = 0f;
            _running = false;
        }

        UpdateUI();
    }

    // Restart = reload the current scene (level restart)
    public void RestartLevel()
    {
        Time.timeScale = 1f;
        AudioListener.pause = false;

        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    public void Stop()   => _running = false;
    public void Resume() => _running = true;

    private void UpdateUI()
    {
        if (timerText == null) return;

        int minutes = Mathf.FloorToInt(_time / 60f);
        int seconds = Mathf.FloorToInt(_time % 60f);
        timerText.text = $"{minutes:00}:{seconds:00}";
    }

    public float TimeRemaining => _time;
}