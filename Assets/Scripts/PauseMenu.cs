using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;

public class PauseMenu : MonoBehaviour
{
    [Header("References")]
    public GameObject pauseMenuPanel;
    public FirstPersonController playerController;

    [Header("Sensitivity Slider")]
    public Slider sensitivitySlider;
    public float minSensitivity = 0.01f;
    public float maxSensitivity = 0.3f;

    private bool isPaused = false;

    void Start()
    {
        if (pauseMenuPanel != null) pauseMenuPanel.SetActive(false);

        if (sensitivitySlider != null && playerController != null)
        {
            sensitivitySlider.value = Mathf.InverseLerp(minSensitivity, maxSensitivity, playerController.mouseSensitivity);
            sensitivitySlider.onValueChanged.AddListener(OnSensitivityChanged);
        }
    }

    void Update()
    {
        if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
            SetPaused(!isPaused);
    }

    public void SetPaused(bool paused)
    {
        isPaused = paused;
        Time.timeScale = isPaused ? 0f : 1f;
        if (pauseMenuPanel != null) pauseMenuPanel.SetActive(isPaused);
        Cursor.lockState = isPaused ? CursorLockMode.None : CursorLockMode.Locked;
        Cursor.visible = isPaused;
    }

    void OnSensitivityChanged(float value)
    {
        if (playerController != null)
            playerController.mouseSensitivity = Mathf.Lerp(minSensitivity, maxSensitivity, value);
    }

    public void Resume() => SetPaused(false);
    public void Quit() => Application.Quit();
}
