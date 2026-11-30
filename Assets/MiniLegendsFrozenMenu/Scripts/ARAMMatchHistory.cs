using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

public static class ARAMMatchHistory
{
    [Serializable]
    public class MatchEntry
    {
        public string utcTime;
        public string mode;
        public string champion;
        public bool victory;
        public bool abandoned;
        public int durationSeconds;
        public int blueScore;
        public int redScore;
        public List<ChampionEntry> champions = new List<ChampionEntry>();
    }

    [Serializable]
    public class ChampionEntry
    {
        public string name;
        public string team;
        public bool localPlayer;
        public int gold;
        public int level;
        public int kills;
        public int deaths;
        public List<string> items = new List<string>();
    }

    [Serializable]
    private class MatchCollection
    {
        public List<MatchEntry> entries = new List<MatchEntry>();
    }

    // In the Editor this is the project folder; in a build it is beside the game executable.
    private static string SaveDirectory => Path.Combine(Directory.GetParent(Application.dataPath).FullName, "GameData");
    private static string SavePath => Path.Combine(SaveDirectory, "aram_match_history.json");

    private static void MigrateOldHistory()
    {
        if (File.Exists(SavePath)) return;
        string oldPath = Path.Combine(Application.persistentDataPath, "aram_match_history.json");
        if (!File.Exists(oldPath)) return;
        Directory.CreateDirectory(SaveDirectory);
        File.Copy(oldPath, SavePath);
    }

    private static void WriteRecords(List<MatchEntry> records)
    {
        Directory.CreateDirectory(SaveDirectory);
        File.WriteAllText(SavePath, JsonUtility.ToJson(new MatchCollection { entries = records }, true));
    }

    public static List<MatchEntry> Read()
    {
        try
        {
            MigrateOldHistory();
            if (!File.Exists(SavePath)) return new List<MatchEntry>();
            MatchCollection data = JsonUtility.FromJson<MatchCollection>(File.ReadAllText(SavePath));
            return data != null && data.entries != null ? data.entries : new List<MatchEntry>();
        }
        catch (Exception e)
        {
            Debug.LogWarning("Cannot read match history: " + e.Message);
            return new List<MatchEntry>();
        }
    }

    public static void Record(bool victory, string champion, int durationSeconds)
    {
        List<MatchEntry> records = Read();
        records.Insert(0, new MatchEntry
        {
            utcTime = DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm 'UTC'"),
            mode = "3v3 ARAM",
            champion = string.IsNullOrWhiteSpace(champion) ? "Unknown" : champion,
            victory = victory,
            durationSeconds = Mathf.Max(0, durationSeconds)
        });
        if (records.Count > 100) records.RemoveRange(100, records.Count - 100);
        try
        {
            WriteRecords(records);
        }
        catch (Exception e)
        {
            Debug.LogError("Cannot save match history: " + e.Message);
        }
    }

    public static void RecordAbandonedMatch(string mode) => RecordFinishedMatch(false, mode, true);

    public static void RecordFinishedMatch(bool victory, string mode, bool abandoned = false)
    {
        ScoreManager score = ScoreManager.Instance;
        Scoreboard board = UnityEngine.Object.FindFirstObjectByType<Scoreboard>();
        InventoryHUD inventory = UnityEngine.Object.FindFirstObjectByType<InventoryHUD>(FindObjectsInactive.Include);
        GameObject localPlayer = SpawnArea.SpawnedPlayer;
        MatchEntry match = new MatchEntry
        {
            utcTime = DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm 'UTC'"),
            mode = mode,
            champion = localPlayer != null ? ChampionName(localPlayer) : "Unknown",
            victory = victory,
            abandoned = abandoned,
            durationSeconds = Mathf.Max(0, Mathf.FloorToInt(Time.timeSinceLevelLoad)),
            blueScore = score != null ? score.BlueScore : 0,
            redScore = score != null ? score.RedScore : 0
        };

        foreach (TeamMember member in UnityEngine.Object.FindObjectsByType<TeamMember>(FindObjectsSortMode.None))
        {
            if (member.team != Team.Blue && member.team != Team.Red) continue;
            if (!member.IsChampionUnit && member.GetComponent<PlayerMovement>() == null &&
                member.GetComponent<EnemyMovement>() == null) continue;

            Level_Gold progression = member.GetComponent<Level_Gold>();
            int kills = 0, deaths = 0;
            if (board != null) board.GetChampionScore(member, out kills, out deaths);
            ChampionEntry entry = new ChampionEntry
            {
                name = ChampionName(member.gameObject),
                team = member.team.ToString(),
                localPlayer = member.gameObject == localPlayer,
                gold = progression != null ? progression.CurrentGold : 0,
                level = progression != null ? progression.currentLevel : 1,
                kills = kills,
                deaths = deaths
            };
            if (entry.localPlayer && inventory != null)
            {
                for (int i = 0; i < inventory.OwnedCount; i++)
                {
                    ItemData item = inventory.GetOwnedItem(i);
                    if (item != null)
                        entry.items.Add(item.GetDisplayName(inventory.GetOwnedItemTier(i)));
                }
            }
            else
            {
                AIEquipment equipment = member.GetComponent<AIEquipment>();
                if (equipment != null)
                    for (int i = 0; i < equipment.OwnedCount; i++)
                    {
                        ItemData item = equipment.GetItem(i);
                        if (item != null)
                            entry.items.Add(item.GetDisplayName(equipment.GetTier(i)));
                    }
            }
            match.champions.Add(entry);
        }
        match.champions.Sort((a, b) =>
        {
            int teamOrder = string.CompareOrdinal(a.team, b.team);
            if (teamOrder != 0) return teamOrder;
            if (a.localPlayer != b.localPlayer) return a.localPlayer ? -1 : 1;
            return string.CompareOrdinal(a.name, b.name);
        });

        List<MatchEntry> records = Read();
        records.Insert(0, match);
        if (records.Count > 100) records.RemoveRange(100, records.Count - 100);
        try
        {
            WriteRecords(records);
        }
        catch (Exception e)
        {
            Debug.LogError("Cannot save match history: " + e.Message);
        }
    }

    private static string ChampionName(GameObject champion)
    {
        if (champion.GetComponent<GoblinScout>() != null) return "Goblin Scout";
        if (champion.GetComponent<BladeAssasin>() != null) return "Blade Assasin";
        if (champion.GetComponent<FootSoldier>() != null) return "Foot Soldier";
        return champion.name.Replace("(Clone)", "").Trim();
    }
}
