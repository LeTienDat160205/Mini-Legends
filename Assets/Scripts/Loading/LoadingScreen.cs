using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;

public class LoadingScreen : MonoBehaviour
{
    public string gameSceneName = "ARAM";
    public Slider progressBar;
    public TMP_Text progressText;
    [SerializeField] private Image[] blueAvatarFrames;
    [SerializeField] private Image[] redAvatarFrames;

    void Start()
    {
        ShowPickedChampion();
        StartCoroutine(LoadMatchAsync());
    }

    private void ShowPickedChampion()
    {
        if (ChampSelectResult.BlueTeam != null && ChampSelectResult.RedTeam != null)
        {
            ShowTeam(blueAvatarFrames, ChampSelectResult.BlueTeam);
            ShowTeam(redAvatarFrames, ChampSelectResult.RedTeam);
            return;
        }
        ChampionData picked = ChampSelectResult.PickedChampion;
        if (picked == null || picked.portrait == null) return;

        Image[] frames = ChampSelectResult.PickedTeam == Team.Red ? redAvatarFrames : blueAvatarFrames;
        int index = ChampSelectResult.PickedSlotIndex;
        if (frames == null || index < 0 || index >= frames.Length || frames[index] == null) return;

        frames[index].sprite = picked.portrait;
        frames[index].preserveAspect = true;
        frames[index].enabled = true;
        TMP_Text name = frames[index].transform.parent.GetComponentInChildren<TMP_Text>(true);
        if (name != null) name.text = picked.displayName;
    }

    private static void ShowTeam(Image[] frames, ChampionData[] roster)
    {
        if (frames == null) return;
        for (int i = 0; i < frames.Length; i++)
        {
            if (frames[i] == null) continue;
            ChampionData champion = roster != null && i < roster.Length ? roster[i] : null;
            frames[i].sprite = champion != null ? champion.portrait : null;
            frames[i].preserveAspect = true;
            frames[i].enabled = champion != null && champion.portrait != null;
            TMP_Text name = frames[i].transform.parent.GetComponentInChildren<TMP_Text>(true);
            if (name != null) name.text = champion != null ? champion.displayName : "";
        }
    }

    IEnumerator LoadMatchAsync()
    {
        AsyncOperation operation = SceneManager.LoadSceneAsync(gameSceneName);
        operation.allowSceneActivation = false;

        while (!operation.isDone)
        {
            float progress = Mathf.Clamp01(operation.progress / 0.9f);

            if (progressBar != null)
                progressBar.value = progress;

            if (progressText != null)
                progressText.text = Mathf.RoundToInt(progress * 100f) + "%";

            if (operation.progress >= 0.9f)
            {
                if (progressBar != null) progressBar.value = 1f;
                if (progressText != null) progressText.text = "100%";

                yield return new WaitForSeconds(0.5f);
                operation.allowSceneActivation = true;
            }

            yield return null;
        }
    }
}
