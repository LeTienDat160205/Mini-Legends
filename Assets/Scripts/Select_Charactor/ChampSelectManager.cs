using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class ChampSelectManager : MonoBehaviour
{
    [SerializeField] private List<ChampionData> allChampions;
    [SerializeField] private ChampionCard cardPrefab;
    [SerializeField] private Transform gridContent;
    [SerializeField] private Button lockInButton;
    [SerializeField] private TMP_InputField searchInput;
    [SerializeField] private string gameSceneName = "GameScene";
    [SerializeField] private PlayerSlot mySlot;   // Ô của người chơi (cột trái), hiện tướng đang chọn
    [Header("Audio")]
    [SerializeField] private PlayerSlot[] allySlots = new PlayerSlot[2];
    [SerializeField] private AudioSource musicSource;
    [SerializeField] private AudioClip selectionMusic;

    private readonly List<ChampionCard> cards = new List<ChampionCard>();
    private ChampionCard selected;

    private void Start()
    {
        if (musicSource == null) musicSource = GetComponent<AudioSource>();
        if (musicSource == null) musicSource = gameObject.AddComponent<AudioSource>();
        musicSource.playOnAwake = false;
        musicSource.spatialBlend = 0f;
        musicSource.loop = true;
        if (selectionMusic != null)
        {
            musicSource.clip = selectionMusic;
            musicSource.Play();
        }
        foreach (ChampionData data in allChampions)
        {
            ChampionCard card = Instantiate(cardPrefab, gridContent);
            card.Setup(data);
            card.Clicked += OnCardClicked;
            cards.Add(card);
        }

        if (mySlot != null) mySlot.SetStatus("Picking...");

        lockInButton.interactable = false;
        lockInButton.onClick.AddListener(OnLockIn);
        searchInput.onValueChanged.AddListener(ApplyFilter);
    }

    private void OnCardClicked(ChampionCard card)
    {
        if (selected != null) selected.SetSelected(false);
        selected = card;
        selected.SetSelected(true);
        if (mySlot != null) mySlot.ShowChampion(card.Data);
        ChampionData[] remaining = GetRemainingChampions(card.Data);
        for (int i = 0; i < allySlots.Length; i++)
        {
            if (allySlots[i] == null) continue;
            allySlots[i].ShowChampion(i < remaining.Length ? remaining[i] : null);
            allySlots[i].SetStatus(i < remaining.Length ? "Picking..." : "Waiting...");
        }
        lockInButton.interactable = true;
    }

    private void OnLockIn()
    {
        if (selected == null) return;

        if (mySlot != null) mySlot.SetStatus("Locked in");
        ChampSelectResult.SetPicked(selected.Data, Team.Blue, 1);
        ChampionData[] remaining = GetRemainingChampions(selected.Data);
        List<ChampionData> allies = new List<ChampionData>();
        if (remaining.Length > 0) allies.Add(remaining[0]);
        allies.Add(selected.Data);
        if (remaining.Length > 1) allies.Add(remaining[1]);
        List<ChampionData> enemies = new List<ChampionData>();
        foreach (ChampionData champion in allChampions)
        {
            if (champion == null || champion.playerPrefab == null) continue;
            enemies.Add(champion);
        }
        // Freeze the enemy order before loading so the portraits match the spawned bots.
        for (int i = enemies.Count - 1; i > 0; i--)
        {
            int j = Random.Range(0, i + 1);
            ChampionData temp = enemies[i];
            enemies[i] = enemies[j];
            enemies[j] = temp;
        }
        ChampSelectResult.SetRoster(allies.ToArray(), enemies.ToArray());
        foreach (PlayerSlot ally in allySlots)
            if (ally != null) ally.SetStatus("Locked in");

        // Chế độ Hướng dẫn: vào thẳng TutorialScene. ARAM: giữ luồng cũ (LoadingScene -> ARAM).
        string target = GameModeSession.Current == GameModeSession.Mode.Tutorial
            ? GameModeSession.TutorialScene
            : gameSceneName;
        SceneManager.LoadScene(target);
    }

    private ChampionData[] GetRemainingChampions(ChampionData picked)
    {
        List<ChampionData> remaining = new List<ChampionData>();
        foreach (ChampionData champion in allChampions)
            if (champion != null && champion != picked && champion.playerPrefab != null)
                remaining.Add(champion);
        return remaining.ToArray();
    }

    private void ApplyFilter(string keyword)
    {
        string key = (keyword ?? "").ToLower();
        foreach (ChampionCard card in cards)
        {
            bool match = key.Length == 0 || card.Data.displayName.ToLower().Contains(key);
            card.gameObject.SetActive(match);
        }
    }
}