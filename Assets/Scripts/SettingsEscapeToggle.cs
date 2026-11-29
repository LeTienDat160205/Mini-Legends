using UnityEngine;

public class SettingsEscapeToggle : MonoBehaviour
{
    [SerializeField] private GameObject settingsPanel;

    private void Update()
    {
        if (settingsPanel != null && Input.GetKeyDown(KeyCode.Escape))
            settingsPanel.SetActive(!settingsPanel.activeSelf);
    }
}
