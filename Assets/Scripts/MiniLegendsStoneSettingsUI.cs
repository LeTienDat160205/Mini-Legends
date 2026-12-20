using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Giao dien SETTINGS rieng cho Mini-Legends.
// Ket noi vao HotkeysSettings, SettingsAudioController va SettingsMenuActions co san.
public class MiniLegendsStoneSettingsUI : MonoBehaviour
{
    [Header("Tabs")]
    public GameObject soundPage;
    public GameObject hotkeysPage;
    public GameObject matchPage;
    public Button soundTabButton;
    public Button hotkeysTabButton;
    public Button matchTabButton;

    [Header("Audio")]
    public Slider masterSlider;
    public Slider musicSlider;
    public Slider sfxSlider;
    public TMP_Text masterValueText;
    public TMP_Text musicValueText;
    public TMP_Text sfxValueText;

    [Header("Controls")]
    public Button qKeyButton;
    public Button eKeyButton;
    public Button pKeyButton;
    public Button bKeyButton;
    public TMP_Text fullScreenButtonText;
    public TMP_Text statusText;

    [Header("Existing components")]
    public HotkeysSettings hotkeys;
    public SettingsAudioController audioController;
    public SettingsMenuActions menuActions;

    private readonly Color tabNormal = new Color(0.08f, 0.19f, 0.24f, 1f);
    private readonly Color tabActive = new Color(0.14f, 0.39f, 0.43f, 1f);

    private void OnEnable()
    {
        if (hotkeys == null) hotkeys = GetComponent<HotkeysSettings>();
        if (menuActions == null) menuActions = GetComponent<SettingsMenuActions>();
        if (audioController == null)
            audioController = FindFirstObjectByType<SettingsAudioController>(FindObjectsInactive.Include);

        SetSliderWithoutNotify(masterSlider, PlayerPrefs.GetFloat("MasterVolume", 1f));
        SetSliderWithoutNotify(musicSlider, PlayerPrefs.GetFloat("MusicVolume", 1f));
        SetSliderWithoutNotify(sfxSlider, PlayerPrefs.GetFloat("SFXVolume", 1f));
        ShowSound();
    }

    private void Update()
    {
        SetPercent(masterValueText, masterSlider);
        SetPercent(musicValueText, musicSlider);
        SetPercent(sfxValueText, sfxSlider);
    }

    private static void SetSliderWithoutNotify(Slider slider, float value)
    {
        if (slider != null) slider.SetValueWithoutNotify(Mathf.Clamp01(value));
    }

    private static void SetPercent(TMP_Text label, Slider slider)
    {
        if (label != null && slider != null)
            label.text = Mathf.RoundToInt(slider.value * 100f) + "%";
    }

    private void SetTab(int selected)
    {
        // Khi chuyen tab, huy thao tac cho nhan phim de tranh bi bat phim nham.
        if (hotkeys != null && hotkeys.enabled)
        {
            hotkeys.enabled = false;
            hotkeys.enabled = true;
        }
        if (soundPage != null) soundPage.SetActive(selected == 0);
        if (hotkeysPage != null) hotkeysPage.SetActive(selected == 1);
        if (matchPage != null) matchPage.SetActive(selected == 2);
        PaintTab(soundTabButton, selected == 0);
        PaintTab(hotkeysTabButton, selected == 1);
        PaintTab(matchTabButton, selected == 2);
        RefreshFullscreenText();
    }

    private void PaintTab(Button button, bool active)
    {
        if (button != null && button.targetGraphic is Image)
            ((Image)button.targetGraphic).color = active ? tabActive : tabNormal;
    }

    public void ShowSound() { SetTab(0); }
    public void ShowHotkeys() { SetTab(1); }
    public void ShowMatch() { SetTab(2); }

    public void CloseSettings()
    {
        PlayerPrefs.Save();
        gameObject.SetActive(false);
    }

    public void ResetSound()
    {
        // Slider duoc SettingsAudioController dang ky nhan su kien khi Start().
        if (masterSlider != null) masterSlider.value = 1f;
        if (musicSlider != null) musicSlider.value = 1f;
        if (sfxSlider != null) sfxSlider.value = 1f;
        if (audioController == null)
        {
            AudioListener.volume = 1f;
            PlayerPrefs.SetFloat("MasterVolume", 1f);
            PlayerPrefs.SetFloat("MusicVolume", 1f);
            PlayerPrefs.SetFloat("SFXVolume", 1f);
        }
        PlayerPrefs.Save();
        ShowStatus("Đã đặt lại ba thanh âm lượng.");
    }

    public void ResetKeys()
    {
        PlayerPrefs.DeleteKey("Hotkey_Q");
        PlayerPrefs.DeleteKey("Hotkey_E");
        PlayerPrefs.DeleteKey("Hotkey_P");
        PlayerPrefs.DeleteKey("Hotkey_B");
        HotkeysSettings.ResetItemKeys();
        HotkeysSettings.ResetMovementMode();
        PlayerPrefs.Save();
        if (hotkeys != null)
        {
            hotkeys.enabled = false;
            hotkeys.enabled = true;
        }
        ShowStatus("Đã đặt lại phím tắt và cách di chuyển WASD.");
    }

    public void ToggleFullscreen()
    {
        Screen.fullScreen = !Screen.fullScreen;
        RefreshFullscreenText();
    }

    public void Resolution720()
    {
        Screen.SetResolution(1280, 720, Screen.fullScreen);
        ShowStatus("Đã chọn độ phân giải 1280 × 720.");
    }

    public void Resolution1080()
    {
        Screen.SetResolution(1920, 1080, Screen.fullScreen);
        ShowStatus("Đã chọn độ phân giải 1920 × 1080.");
    }

    private void RefreshFullscreenText()
    {
        if (fullScreenButtonText != null)
            fullScreenButtonText.text = "TOÀN MÀN HÌNH: " + (Screen.fullScreen ? "BẬT" : "TẮT");
    }

    private void ShowStatus(string message)
    {
        if (statusText != null) statusText.text = message;
    }

    public void ExitMatch()
    {
        if (menuActions != null) menuActions.ExitMatch();
        else Debug.LogWarning("Chưa tìm thấy SettingsMenuActions để rời trận.", this);
    }
}
