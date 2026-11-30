
using UnityEngine;
using UnityEngine.SceneManagement;

public class SettingsMenuActions : MonoBehaviour
{
    public void ExitGame()
    {
        Time.timeScale = 1f;
        PlayerPrefs.Save();
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    public void ExitMatch()
    {
        string scene = SceneManager.GetActiveScene().name;
        if ((scene == "ARAM" || scene == "TutorialScene") && !Nexus.MatchEnded)
            ARAMMatchHistory.RecordAbandonedMatch(scene == "ARAM" ? "3v3 ARAM" : "Tutorial");
        ARAMMatchSave.Delete();
        // Dat lai toc do game binh thuong
        Time.timeScale = 1f;

        // Quay ve man hinh chon che do
        if (Application.CanStreamedLevelBeLoaded("ModeMenu_Frozen"))
        {
            SceneManager.LoadScene("ModeMenu_Frozen");
        }
        else
        {
            Debug.LogError(
                "Chua them ModeMenu_Frozen vao Scene List!"
            );
        }
    }
}
