using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Audio;
using TMPro;

public class SettingsManager : MonoBehaviour
{
    [Header("Audio Settings")]
    public AudioMixer mainMixer;
    public Slider masterVolumeSlider;
    public Slider playerVolumeSlider;
    public Slider enemyVolumeSlider;
    public Slider environmentVolumeSlider;

    [Header("Graphics and Display")]
    public Toggle fullscreenToggle;
    public TMP_Dropdown qualityDropdown;

    [Header("Brightness")]
    public Slider brightnessSlider;
    public Image brightnessOverlay; // BrightnessOverlay image

    [Header("Controls")]
    public UnityEngine.UI.Slider mouseSensitivitySlider;

    void Start()
    {
        // --- Audio ---
        if (masterVolumeSlider != null)
        {
            float savedMaster = PlayerPrefs.GetFloat("MasterVolume", 1f);
            masterVolumeSlider.value = savedMaster;
            masterVolumeSlider.onValueChanged.AddListener(SetMasterVolume);
        }


        // --- Display and graphics ---
        if (fullscreenToggle != null)
        {
            // Read the current fullscreen state
            fullscreenToggle.isOn = Screen.fullScreen;
            fullscreenToggle.onValueChanged.AddListener(SetFullscreen);
        }

        if (qualityDropdown != null)
        {
            // Read the current quality level
            qualityDropdown.value = QualitySettings.GetQualityLevel();
            qualityDropdown.RefreshShownValue();
            qualityDropdown.onValueChanged.AddListener(SetQuality);
        }

        // --- Brightness ---
        if (brightnessSlider != null && brightnessOverlay != null)
        {
            // Default 1 (maximum brightness)
            float savedBrightness = PlayerPrefs.GetFloat("Brightness", 1f);
            brightnessSlider.value = savedBrightness;
            ApplyBrightness(savedBrightness);
            brightnessSlider.onValueChanged.AddListener(SetBrightness);
        }

        if (mouseSensitivitySlider != null)
        {
            // 100 is the default when the player has not changed it
            mouseSensitivitySlider.value = PlayerPrefs.GetFloat("MouseSensitivity", 100.0f);
            mouseSensitivitySlider.onValueChanged.AddListener(SetMouseSensitivity);
        }
    }

    // Audio
    public void SetMasterVolume(float vol)
    {
        mainMixer.SetFloat("MasterVolume", Mathf.Log10(vol) * 20);
        PlayerPrefs.SetFloat("MasterVolume", vol);
    }


    // Display and graphics
    public void SetFullscreen(bool isFullscreen)
    {
        Screen.fullScreen = isFullscreen;
    }

    public void SetQuality(int qualityIndex)
    {
        // Indices: 0 - Low, 1 - Medium, 2 - High
        QualitySettings.SetQualityLevel(qualityIndex);
    }

    // Brightness
    public void SetBrightness(float value)
    {
        PlayerPrefs.SetFloat("Brightness", value);
        ApplyBrightness(value);
    }

    public void SetMouseSensitivity(float value)
    {
        // Saved under the "MouseSensitivity" key
        PlayerPrefs.SetFloat("MouseSensitivity", value);
    }

    private void ApplyBrightness(float value)
    {
        if (brightnessOverlay != null)
        {
            // Current overlay color
            Color c = brightnessOverlay.color;
            // Slider 1 (max) -> alpha 0 (invisible).
            // Slider 0.2 (min) -> alpha 0.8 (very dark).
            c.a = 1f - value;
            brightnessOverlay.color = c;
        }
    }
}