using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Audio;
using TMPro; // Обов'язково для Dropdown

public class SettingsManager : MonoBehaviour
{
    [Header("Налаштування Звуку")]
    public AudioMixer mainMixer;
    public Slider masterVolumeSlider;
    public Slider playerVolumeSlider;
    public Slider enemyVolumeSlider;
    public Slider environmentVolumeSlider;

    [Header("Графіка та Екран")]
    public Toggle fullscreenToggle;
    public TMP_Dropdown qualityDropdown;

    [Header("Яскравість")]
    public Slider brightnessSlider;
    public Image brightnessOverlay; // Сюди перетягнемо наш BrightnessOverlay

    [Header("Управління")]
    public UnityEngine.UI.Slider mouseSensitivitySlider;

    void Start()
    {
        // --- ЗВУК ---
        if (masterVolumeSlider != null)
        {
            float savedMaster = PlayerPrefs.GetFloat("MasterVolume", 1f);
            masterVolumeSlider.value = savedMaster;
            masterVolumeSlider.onValueChanged.AddListener(SetMasterVolume);
        }

        // (Тут твій старий код для завантаження інших слайдерів звуку)

        // --- ЕКРАН ТА ГРАФІКА ---
        if (fullscreenToggle != null)
        {
            // Unity сам знає, чи ми у вікні, зчитуємо це
            fullscreenToggle.isOn = Screen.fullScreen;
            fullscreenToggle.onValueChanged.AddListener(SetFullscreen);
        }

        if (qualityDropdown != null)
        {
            // Зчитуємо поточну якість Unity
            qualityDropdown.value = QualitySettings.GetQualityLevel();
            qualityDropdown.RefreshShownValue();
            qualityDropdown.onValueChanged.AddListener(SetQuality);
        }

        // --- ЯСКРАВІСТЬ ---
        if (brightnessSlider != null && brightnessOverlay != null)
        {
            // За замовчуванням 1 (максимальна яскравість)
            float savedBrightness = PlayerPrefs.GetFloat("Brightness", 1f);
            brightnessSlider.value = savedBrightness;
            ApplyBrightness(savedBrightness);
            brightnessSlider.onValueChanged.AddListener(SetBrightness);
        }

        if (mouseSensitivitySlider != null)
        {
            // 2.0f - це значення за замовчуванням, якщо гравець ще нічого не змінював
            mouseSensitivitySlider.value = PlayerPrefs.GetFloat("MouseSensitivity", 100.0f);
            mouseSensitivitySlider.onValueChanged.AddListener(SetMouseSensitivity);
        }
    }

    // МЕТОДИ ДЛЯ ЗВУКУ
    public void SetMasterVolume(float vol)
    {
        mainMixer.SetFloat("MasterVolume", Mathf.Log10(vol) * 20);
        PlayerPrefs.SetFloat("MasterVolume", vol);
    }

    // (Тут твої старі методи для інших звуків та чутливості миші)

    // МЕТОДИ ДЛЯ ЕКРАНА ТА ГРАФІКИ
    public void SetFullscreen(bool isFullscreen)
    {
        Screen.fullScreen = isFullscreen;
    }

    public void SetQuality(int qualityIndex)
    {
        // Індекси відповідають: 0 - Low, 1 - Medium, 2 - High
        QualitySettings.SetQualityLevel(qualityIndex);
    }

    // МЕТОДИ ДЛЯ ЯСКРАВОСТІ
    public void SetBrightness(float value)
    {
        PlayerPrefs.SetFloat("Brightness", value);
        ApplyBrightness(value);
    }

    public void SetMouseSensitivity(float value)
    {
        // Зберігаємо налаштування під ключем "MouseSensitivity"
        PlayerPrefs.SetFloat("MouseSensitivity", value);
    }

    private void ApplyBrightness(float value)
    {
        if (brightnessOverlay != null)
        {
            // Беремо колір панелі
            Color c = brightnessOverlay.color;
            // Якщо значення слайдера 1 (макс), альфа буде 0 (невидима).
            // Якщо значення 0.2 (мін), альфа буде 0.8 (дуже темно).
            c.a = 1f - value;
            brightnessOverlay.color = c;
        }
    }
}