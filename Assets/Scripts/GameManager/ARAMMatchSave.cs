using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.SceneManagement;

// One local, versioned checkpoint for an unfinished ARAM match.
public class ARAMMatchSave : MonoBehaviour
{
    [Serializable] private class ItemState { public string name; public int tier; }
    [Serializable] private class ActorState
    {
        public Team team;
        public int championType, level, xp, gold;
        public float health;
        public Vector3 position;
        public List<ItemState> items = new List<ItemState>();
    }
    [Serializable] private class StructureState { public string name; public int team; public int type; public float health; }
    [Serializable] private class WaveState
    {
        public Team team;
        public int index, bonus, afterTen, baseline;
        public bool spectral;
        public float attack, defense, health, remaining;
    }
    [Serializable] private class MinionState
    {
        public Team team;
        public string prefab;
        public bool spectral;
        public int wave;
        public float attack, defense, maxHealth, health;
        public Vector3 position;
    }
    [Serializable] private class MatchState
    {
        public int version = 1;
        public Team playerTeam;
        public int playerType, blueScore, redScore;
        public float elapsed;
        public List<ActorState> actors = new List<ActorState>();
        public List<StructureState> structures = new List<StructureState>();
        public List<WaveState> waves = new List<WaveState>();
        public List<MinionState> minions = new List<MinionState>();
    }

    private static string PathName => Path.Combine(Application.persistentDataPath, "aram_checkpoint.json");
    private static MatchState pending;
    private bool ready;
    private float nextSave;
    public static bool HasSave => File.Exists(PathName);
    public static void StartNewMatchIfNeeded() { if (pending == null) Delete(); }

    public static void Delete()
    {
        pending = null;
        try { if (HasSave) File.Delete(PathName); }
        catch (Exception e) { Debug.LogWarning("Cannot delete ARAM checkpoint: " + e.Message); }
    }

    public static bool PrepareResume(FrozenMenuData database)
    {
        try
        {
            MatchState state = JsonUtility.FromJson<MatchState>(File.ReadAllText(PathName));
            if (state == null || state.version != 1 || database == null) return false;
            foreach (FrozenMenuData.ChampionEntry entry in database.champions)
            {
                ChampionData champion = entry != null ? entry.champion : null;
                if (champion == null || TypeOf(champion.playerPrefab) != state.playerType) continue;
                ChampSelectResult.SetPicked(champion, state.playerTeam, 0);
                // Let the match manager assemble the other five champions.
                ChampSelectResult.BlueTeam = null;
                ChampSelectResult.RedTeam = null;
                pending = state;
                return true;
            }
            Debug.LogError("The saved champion is missing from the menu database.");
        }
        catch (Exception e) { Debug.LogWarning("Cannot read ARAM checkpoint: " + e.Message); }
        return false;
    }

    private static int TypeOf(GameObject actor)
    {
        if (actor == null) return -1;
        if (actor.GetComponent<FootSoldier>() != null) return 0;
        if (actor.GetComponent<GoblinScout>() != null) return 1;
        return actor.GetComponent<BladeAssasin>() != null ? 2 : -1;
    }

    private IEnumerator Start()
    {
        if (SceneManager.GetActiveScene().name != "ARAM") yield break;
        // InventoryHUD and ShopManager bind on Start, after champion spawning.
        yield return null;
        if (pending != null)
        {
            Restore(pending);
            pending = null;
        }
        ready = true;
        nextSave = Time.unscaledTime + 15f;
    }

    private void Update()
    {
        if (!ready || Time.unscaledTime < nextSave || Nexus.MatchEnded) return;
        nextSave = Time.unscaledTime + 15f;
        Save();
    }

    private void OnApplicationPause(bool paused) { if (paused && ready && !Nexus.MatchEnded) Save(); }
    private void OnApplicationQuit() { if (ready && !Nexus.MatchEnded) Save(); }

    private static ItemData FindItem(ShopManager shop, string itemName)
    {
        if (shop == null || shop.AvailableItems == null) return null;
        foreach (ItemData item in shop.AvailableItems)
            if (item != null && item.name == itemName) return item;
        return null;
    }

    private void Save()
    {
        if (SpawnArea.SpawnedPlayer == null) return;
        try
        {
            MatchState state = new MatchState();
            TeamMember local = SpawnArea.SpawnedPlayer.GetComponent<TeamMember>();
            state.playerTeam = local.team;
            state.playerType = TypeOf(SpawnArea.SpawnedPlayer);
            if (state.playerType < 0) return;
            ScoreManager score = ScoreManager.Instance;
            if (score != null) { state.blueScore = score.BlueScore; state.redScore = score.RedScore; }
            InventoryHUD inventory = FindFirstObjectByType<InventoryHUD>(FindObjectsInactive.Include);
            foreach (TeamMember member in FindObjectsByType<TeamMember>(FindObjectsSortMode.None))
            {
                int type = TypeOf(member.gameObject);
                if (type < 0 || member.GetComponent<Level_Gold>() == null) continue;
                Level_Gold wallet = member.GetComponent<Level_Gold>();
                ActorState actor = new ActorState { team = member.team, championType = type,
                    level = wallet.currentLevel, xp = wallet.currentXP, gold = wallet.CurrentGold,
                    health = member.CurrentHeart, position = member.transform.position };
                bool human = member.gameObject == SpawnArea.SpawnedPlayer;
                if (human && inventory != null)
                    for (int i = 0; i < inventory.OwnedCount; i++)
                    {
                        ItemData item = inventory.GetOwnedItem(i);
                        if (item != null) actor.items.Add(new ItemState { name = item.name, tier = inventory.GetOwnedItemTier(i) });
                    }
                AIEquipment ai = member.GetComponent<AIEquipment>();
                if (!human && ai != null)
                    for (int i = 0; i < ai.OwnedCount; i++)
                    {
                        ItemData item = ai.GetItem(i);
                        if (item != null) actor.items.Add(new ItemState { name = item.name, tier = ai.GetTier(i) });
                    }
                state.actors.Add(actor);
            }
            foreach (ARAMCombatStructure structure in FindObjectsByType<ARAMCombatStructure>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                float hp = structure.structureType == ARAMCombatStructure.StructureType.Nexus
                    ? structure.GetComponent<Nexus>().CurrentHealth : structure.CurrentHealth;
                state.structures.Add(new StructureState { name = structure.name, team = (int)structure.team,
                    type = (int)structure.structureType, health = hp });
            }
            foreach (MinionSpawn spawn in FindObjectsByType<MinionSpawn>(FindObjectsSortMode.None))
            {
                state.elapsed = Mathf.Max(state.elapsed, spawn.ElapsedSeconds);
                state.waves.Add(new WaveState { team = spawn.SpawnTeam, index = spawn.WaveIndex,
                    bonus = spawn.WaveBonusCount, afterTen = spawn.WavesAfterTenMinutes,
                    spectral = spawn.SpectralUnlocked, baseline = spawn.SpectralBaselineBonus,
                    attack = spawn.SpectralBaseAttack, defense = spawn.SpectralBaseDefense,
                    health = spawn.SpectralBaseHealth, remaining = spawn.SecondsToNextWave });
            }
            foreach (Minion minion in FindObjectsByType<Minion>(FindObjectsSortMode.None))
            {
                if (minion.CurrentHealth <= 0f) continue;
                state.minions.Add(new MinionState { team = minion.Team, prefab = minion.name.Replace("(Clone)", "").Trim(),
                    spectral = minion.name.Contains("Spectral"), wave = minion.WaveIndex,
                    attack = minion.WaveAttack, defense = minion.WaveDefense, maxHealth = minion.MaxHealth,
                    health = minion.CurrentHealth, position = minion.transform.position });
            }
            string temp = PathName + ".tmp";
            File.WriteAllText(temp, JsonUtility.ToJson(state));
            if (File.Exists(PathName)) File.Delete(PathName);
            File.Move(temp, PathName);
        }
        catch (Exception e) { Debug.LogWarning("Cannot save ARAM match: " + e.Message); }
    }

    private void Restore(MatchState state)
    {
        ShopManager shop = FindFirstObjectByType<ShopManager>(FindObjectsInactive.Include);
        InventoryHUD inventory = FindFirstObjectByType<InventoryHUD>(FindObjectsInactive.Include);
        foreach (TeamMember member in FindObjectsByType<TeamMember>(FindObjectsSortMode.None))
        {
            int type = TypeOf(member.gameObject);
            if (type < 0) continue;
            ActorState saved = state.actors.Find(a => a.team == member.team && a.championType == type);
            if (saved == null) continue;
            Level_Gold wallet = member.GetComponent<Level_Gold>();
            if (wallet != null) wallet.RestoreProgress(saved.level, saved.xp, saved.gold);
            Stat stat = member.GetComponent<Stat>();
            bool human = member.gameObject == SpawnArea.SpawnedPlayer;
            foreach (ItemState entry in saved.items)
            {
                ItemData item = FindItem(shop, entry.name);
                if (item == null || entry.tier < 0 || entry.tier >= item.TierCount) continue;
                ItemTier tier = item.GetTier(entry.tier);
                if (stat != null) stat.AddBonus(tier.attack, tier.attackSpeed, tier.attackRange,
                    tier.heart, tier.defend, tier.speed);
                if (human) { inventory?.RestoreItem(item, entry.tier); shop?.RestoreOwnedItem(item, entry.tier); }
                else member.GetComponent<AIEquipment>()?.RestoreItem(item, entry.tier);
            }
            member.transform.position = saved.position;
            Rigidbody2D body = member.GetComponent<Rigidbody2D>();
            if (body != null) { body.position = saved.position; body.linearVelocity = Vector2.zero; }
            member.RestoreHealth(saved.health);
        }
        foreach (StructureState saved in state.structures)
        {
            foreach (ARAMCombatStructure structure in FindObjectsByType<ARAMCombatStructure>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (structure.name != saved.name || (int)structure.team != saved.team ||
                    (int)structure.structureType != saved.type) continue;
                if (structure.structureType == ARAMCombatStructure.StructureType.Nexus)
                    structure.GetComponent<Nexus>()?.RestoreHealth(saved.health);
                else if (structure.structureType == ARAMCombatStructure.StructureType.Inhibitor)
                    structure.RestoreInhibitor(saved.health);
                else if (structure.structureType == ARAMCombatStructure.StructureType.Turret)
                {
                    TeamMember turret = structure.GetComponent<TeamMember>();
                    if (turret != null)
                    {
                        turret.RestoreHealth(saved.health);
                        if (saved.health <= 0f) turret.gameObject.SetActive(false);
                    }
                }
                break;
            }
        }
        foreach (WaveState saved in state.waves)
        {
            MinionSpawn spawn = SpawnFor(saved.team);
            if (spawn != null) spawn.RestoreWave(saved.index, saved.bonus, saved.afterTen,
                saved.spectral, saved.baseline, saved.attack, saved.defense, saved.health,
                saved.remaining, state.elapsed);
        }
        foreach (MinionState saved in state.minions)
        {
            MinionSpawn spawn = SpawnFor(saved.team);
            GameObject prefab = spawn != null ? spawn.FindMinionPrefab(saved.spectral, saved.prefab) : null;
            if (prefab == null) continue;
            GameObject unit = Instantiate(prefab, saved.position, Quaternion.identity);
            Minion minion = unit.GetComponent<Minion>();
            if (minion == null) minion = unit.AddComponent<Minion>();
            minion.Initialize(saved.team);
            minion.ConfigureWaveStats(saved.wave, saved.attack, saved.defense, saved.maxHealth);
            minion.RestoreWaveHealth(saved.health);
        }
        ScoreManager.Instance?.RestoreScores(state.blueScore, state.redScore);
        Physics2D.SyncTransforms();
    }

    private static MinionSpawn SpawnFor(Team team)
    {
        foreach (MinionSpawn spawn in FindObjectsByType<MinionSpawn>(FindObjectsSortMode.None))
            if (spawn.SpawnTeam == team) return spawn;
        return null;
    }
}
