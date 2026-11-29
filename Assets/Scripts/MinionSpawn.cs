using System.Collections;
using UnityEngine;

/// <summary>
/// Spawns configurable waves of minions, safely away from solid structures.
/// Each team's MinionSpawn GameObject itself can serve as spawn point.
/// Based on ARAM_3v3_SpawnFix; does not change Minion.cs.
/// </summary>
public class MinionSpawn : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private GameObject[] minionPrefabs;
    [Tooltip("Leave empty to spawn at this MinionSpawn GameObject position.")]
    [SerializeField] private Transform spawnPoint;
    [SerializeField] private Team team = Team.Blue;
    [SerializeField] private GameObject spectralWolfPrefab;

    [Header("Wave Balance")]
    [SerializeField, Min(1)] private int minionsPerWave = 6;
    [SerializeField, Min(1f)] private float waveInterval = 30f;
    [SerializeField, Min(0f)] private float firstWaveDelay = 10f;
    [SerializeField, Min(0f)] private float perMinionDelay = 0.2f;

    [Header("Formation & Safe Spawn")]
    [SerializeField, Min(0.1f)] private float spacing = 1.5f;
    [Tooltip("Pause before starting a second group of three, if wave size > 3.")]
    [SerializeField, Min(0f)] private float groupDelay = 2f;
    [SerializeField, Min(0f)] private float extraClearance = 0.15f;
    [SerializeField, Min(0f)] private float maxSpawnWait = 3f;
    [SerializeField, Min(1)] private int searchRings = 8;
    private int waveIndex;
    private int waveBonusCount;
    private int wavesAfterTenMinutes;
    private bool spectralUnlocked;
    private int spectralBaselineBonus;
    private float spectralBaseAttack, spectralBaseDefense, spectralBaseHealth;
    private float nextWaveTime;
    private float elapsedBeforeRestore;
    public float ElapsedSeconds => elapsedBeforeRestore + Time.timeSinceLevelLoad;
    public int WaveIndex => waveIndex;
    public int WaveBonusCount => waveBonusCount;
    public int WavesAfterTenMinutes => wavesAfterTenMinutes;
    public bool SpectralUnlocked => spectralUnlocked;
    public int SpectralBaselineBonus => spectralBaselineBonus;
    public float SpectralBaseAttack => spectralBaseAttack;
    public float SpectralBaseDefense => spectralBaseDefense;
    public float SpectralBaseHealth => spectralBaseHealth;
    public float SecondsToNextWave => Mathf.Max(0f, nextWaveTime - Time.time);
    public GameObject GetMinionPrefab(bool spectral, int index)
    {
        if (spectral) return spectralWolfPrefab;
        return minionPrefabs != null && minionPrefabs.Length > 0
            ? minionPrefabs[Mathf.Abs(index) % minionPrefabs.Length] : null;
    }
    public GameObject FindMinionPrefab(bool spectral, string prefabName)
    {
        if (spectral) return spectralWolfPrefab;
        if (minionPrefabs != null)
            foreach (GameObject prefab in minionPrefabs)
                if (prefab != null && prefab.name == prefabName) return prefab;
        return GetMinionPrefab(false, 0);
    }
    public Team SpawnTeam => team;
    public void RestoreWave(int index, int bonus, int afterTen, bool unlocked, int baseline,
        float attack, float defense, float health, float remaining, float elapsed)
    {
        waveIndex = Mathf.Max(0, index);
        waveBonusCount = Mathf.Max(0, bonus);
        wavesAfterTenMinutes = Mathf.Max(0, afterTen);
        spectralUnlocked = unlocked;
        spectralBaselineBonus = baseline;
        spectralBaseAttack = attack;
        spectralBaseDefense = defense;
        spectralBaseHealth = health;
        nextWaveTime = Time.time + Mathf.Max(0f, remaining);
        elapsedBeforeRestore = Mathf.Max(0f, elapsed - Time.timeSinceLevelLoad);
    }

    private CharacterStatData WolfData
    {
        get
        {
            if (minionPrefabs == null) return null;
            foreach (GameObject prefab in minionPrefabs)
            {
                if (prefab == null) continue;
                Stat stat = prefab.GetComponent<Stat>();
                if (stat != null && stat.Data != null) return stat.Data;
            }
            return null;
        }
    }

    private void OnEnable()
    {
        ARAMCombatStructure.InhibitorDestroyed += OnInhibitorDestroyed;
    }

    private void OnDisable()
    {
        ARAMCombatStructure.InhibitorDestroyed -= OnInhibitorDestroyed;
    }

    private void OnInhibitorDestroyed(ARAMCombatStructure inhibitor)
    {
        if (inhibitor == null || spectralWolfPrefab == null) return;
        Team destroyedTeam = inhibitor.team == ARAMCombatStructure.Team.Blue ? Team.Blue : Team.Red;
        if (destroyedTeam != team || spectralUnlocked) return;
        CharacterStatData wolf = WolfData;
        spectralBaselineBonus = waveBonusCount;
        spectralBaseAttack = 3f * ((wolf != null ? wolf.attack : 200f) + 5f * waveBonusCount);
        spectralBaseDefense = 3f * (wolf != null ? wolf.defend : 10f);
        spectralBaseHealth = 3f * ((wolf != null ? wolf.heart : 1800f) + 150f * waveBonusCount);
        spectralUnlocked = true;
        StartCoroutine(SpawnImmediateSpectralWolves(waveBonusCount));
    }

    private IEnumerator SpawnImmediateSpectralWolves(int bonusAtDestruction)
    {
        yield return SpawnUnits(3, true, true, bonusAtDestruction);
    }

    private IEnumerator Start()
    {
        if (nextWaveTime <= 0f) nextWaveTime = Time.time + firstWaveDelay;

        while (true)
        {
            while (nextWaveTime > Time.time) yield return null;
            float startTime = Time.time;
            yield return SpawnWave();
            float elapsed = Time.time - startTime;
            nextWaveTime = Time.time + Mathf.Max(0.1f, waveInterval - elapsed);
        }
    }

    private IEnumerator SpawnWave()
    {
        if (minionPrefabs == null || minionPrefabs.Length == 0)
        {
            Debug.LogWarning("[MinionSpawn] No minion prefabs assigned.", this);
            yield break;
        }

        if (waveIndex > 0)
        {
            if (ElapsedSeconds < 600f) waveBonusCount++;
            else if (++wavesAfterTenMinutes % 2 == 0) waveBonusCount++;
        }

        bool empowered = spectralUnlocked;
        foreach (ARAMCombatStructure structure in FindObjectsByType<ARAMCombatStructure>(FindObjectsSortMode.None))
        {
            if (structure.structureType != ARAMCombatStructure.StructureType.Inhibitor || !structure.isDestroyed) continue;
            Team destroyedTeam = structure.team == ARAMCombatStructure.Team.Blue ? Team.Blue : Team.Red;
            if (destroyedTeam == team)
            {
                if (!spectralUnlocked) OnInhibitorDestroyed(structure);
                empowered = true;
                break;
            }
        }
        int waveSize = minionsPerWave + (empowered && spectralWolfPrefab != null ? 1 : 0);
        yield return SpawnUnits(waveSize, false, empowered, waveBonusCount);
        waveIndex++;
    }

    private IEnumerator SpawnUnits(int waveSize, bool spectralOnly, bool empowered, int bonusForWave)
    {
        Transform origin = spawnPoint != null ? spawnPoint : transform;
        Vector3 forward = team == Team.Red ? Vector3.left : Vector3.right;
        Vector3 lateral = Vector3.up;

        for (int i = 0; i < waveSize; i++)
        {
            if (i > 0 && !spectralOnly)
            {
                if (i % 3 == 0 && groupDelay > 0f)
                    yield return new WaitForSeconds(groupDelay);
                else if (perMinionDelay > 0f)
                    yield return new WaitForSeconds(perMinionDelay);
            }

            GameObject prefab = spectralOnly || (empowered && i >= minionsPerWave)
                ? spectralWolfPrefab : minionPrefabs[i % minionPrefabs.Length];
            if (prefab == null) continue;

            int row = i / 3 + (spectralOnly ? 1 : 0);
            int column = i % 3;
            // Fill a row vertically; additional rows advance toward mid-lane.
            // For 1 or 2 minions, keep the row centered.
            int thisRowCount = Mathf.Min(3, waveSize - (i / 3) * 3);
            float centeredColumn = column - (thisRowCount - 1) * 0.5f;
            Vector3 desired = origin.position + forward * (row * spacing) + lateral * (centeredColumn * spacing);

            Collider2D prefabCollider = prefab.GetComponent<Collider2D>();
            Vector3 safePosition;
            bool found = FindFreePosition(desired, forward, prefabCollider, out safePosition);
            float deadline = Time.time + maxSpawnWait;
            while (!found && Time.time < deadline)
            {
                yield return new WaitForSeconds(0.25f);
                found = FindFreePosition(desired, forward, prefabCollider, out safePosition);
            }

            if (!found)
            {
                Debug.LogWarning($"[MinionSpawn] Skipped blocked slot {i}. Move MinionSpawn away from Nexus/walls.", this);
                continue;
            }

            GameObject minion = Instantiate(prefab, safePosition, Quaternion.identity);
            TeamMember member = minion.GetComponent<TeamMember>();
            if (member != null) member.team = team;
            Minion behaviour = minion.GetComponent<Minion>();
            if (behaviour == null) behaviour = minion.AddComponent<Minion>();
            behaviour.Initialize(team);
            if (spectralOnly || (empowered && i >= minionsPerWave))
            {
                int laterBonuses = Mathf.Max(0, bonusForWave - spectralBaselineBonus);
                behaviour.ConfigureWaveStats(waveIndex, spectralBaseAttack + 5f * laterBonuses,
                    spectralBaseDefense, spectralBaseHealth + 150f * laterBonuses);
            }
            else
            {
                CharacterStatData wolf = WolfData;
                behaviour.ConfigureWaveStats(waveIndex,
                    (wolf != null ? wolf.attack : 200f) + 5f * bonusForWave,
                    wolf != null ? wolf.defend : 10f,
                    (wolf != null ? wolf.heart : 1800f) + 150f * bonusForWave);
            }
        }
    }

    private bool FindFreePosition(Vector3 desired, Vector3 forward, Collider2D prefabCollider, out Vector3 result)
    {
        Physics2D.SyncTransforms();
        for (int ring = 0; ring <= searchRings; ring++)
        {
            int samples = ring == 0 ? 1 : 12;
            for (int sample = 0; sample < samples; sample++)
            {
                float angle = sample * Mathf.PI * 2f / samples;
                Vector3 candidate = desired +
                    (forward * (0.5f + Mathf.Abs(Mathf.Cos(angle))) +
                     Vector3.up * Mathf.Sin(angle)) * (ring * 0.5f);
                if (IsOccupied(candidate, prefabCollider)) continue;
                result = candidate;
                return true;
            }
        }
        result = desired;
        return false;
    }

    private bool IsOccupied(Vector3 position, Collider2D prefabCollider)
    {
        Collider2D[] hits;
        Vector2 offset = prefabCollider != null ? prefabCollider.offset : Vector2.zero;
        Vector2 center = (Vector2)position + offset;
        Vector2 scale = prefabCollider != null ? prefabCollider.transform.lossyScale : Vector2.one;
        float sx = Mathf.Abs(scale.x);
        float sy = Mathf.Abs(scale.y);

        if (prefabCollider is CapsuleCollider2D capsule)
            hits = Physics2D.OverlapCapsuleAll(center,
                Vector2.Scale(capsule.size, new Vector2(sx, sy)) + Vector2.one * extraClearance,
                capsule.direction, 0f);
        else if (prefabCollider is BoxCollider2D box)
            hits = Physics2D.OverlapBoxAll(center,
                Vector2.Scale(box.size, new Vector2(sx, sy)) + Vector2.one * extraClearance, 0f);
        else if (prefabCollider is CircleCollider2D circle)
            hits = Physics2D.OverlapCircleAll(center,
                circle.radius * Mathf.Max(sx, sy) + extraClearance);
        else
            hits = Physics2D.OverlapCircleAll(center, 0.5f + extraClearance);

        foreach (Collider2D hit in hits)
            if (hit != null && hit.enabled && !hit.isTrigger)
                return true;
        return false;
    }
}
