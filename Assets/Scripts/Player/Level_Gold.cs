using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

public class Level_Gold : MonoBehaviour
{
    [Header("Level and experience")]
    [Min(1)] public int maxLevel = 15;
    [Min(1)] public int currentLevel = 1;
    [Min(1)] public int xpForLevelUp = 100;
    [Min(0)] public int currentXP;
    [Min(0), SerializeField] private int xpIncreasePerLevel = 50;

    [Header("Gold")]
    [Min(0), SerializeField] private int currentGold = 600;
    public int CurrentGold => currentGold;

    [Header("Kill rewards: gold / XP")]
    [SerializeField] private Vector2Int minionReward = new Vector2Int(50, 40);
    [SerializeField] private Vector2Int championReward = new Vector2Int(175, 100);

    private static readonly int[] XpToNextLevel =
        { 90, 160, 230, 310, 390, 470, 550, 650, 760, 880, 1010, 1150, 1300, 1460 };

    public event Action ProgressChanged;
    public event Action<int> LevelChanged;

    private int baseXPForLevelUp;
    private int killStreak;
    [SerializeField] private TMP_Text levelText;
    private SpriteRenderer effectRenderer;
    private Animator effectAnimator;
    private PlayableGraph effectGraph;
    private Coroutine effectRoutine;

    private void Awake()
    {
        maxLevel = Mathf.Max(1, maxLevel);
        currentLevel = Mathf.Clamp(currentLevel, 1, maxLevel);
        baseXPForLevelUp = Mathf.Max(1, xpForLevelUp);
        xpForLevelUp = RequiredXP(currentLevel);
        currentGold = Mathf.Max(0, currentGold);
        currentXP = currentLevel >= maxLevel ? 0 : Mathf.Clamp(currentXP, 0, xpForLevelUp - 1);
        HealthBar healthBar = GetComponentInChildren<HealthBar>(true);
        if (levelText == null && healthBar != null)
            levelText = healthBar.transform.Find("LevelText")?.GetComponent<TMP_Text>();
        RefreshLevelText();
    }

    public void AddXP(int amount)
    {
        if (amount <= 0 || currentLevel >= maxLevel) return;

        currentXP = (int)Math.Min((long)currentXP + amount, int.MaxValue);
        Debug.Log($"[Level_Gold] {name} nhận {amount} XP ({currentXP}/{xpForLevelUp}), cấp {currentLevel}.", this);
        while (currentLevel < maxLevel && currentXP >= xpForLevelUp)
        {
            Stat stat = GetComponent<Stat>();
            float previousMaxHeart = stat != null ? stat.Heart : 0f;
            currentXP -= xpForLevelUp;
            currentLevel++;
            xpForLevelUp = RequiredXP(currentLevel);
            TeamMember member = GetComponent<TeamMember>();
            if (member != null && stat != null)
                member.ApplyLevelUpHeart(stat.Heart - previousMaxHeart);
            Debug.Log($"[Level_Gold] {name} LÊN CẤP {currentLevel}! XP còn {currentXP}/{xpForLevelUp}.", this);
            RefreshLevelText();
            PlayLevelUpAnimation();
            LevelChanged?.Invoke(currentLevel);
        }

        if (currentLevel >= maxLevel) currentXP = 0;
        ProgressChanged?.Invoke();
    }

    public void AddGold(int amount)
    {
        if (amount <= 0) return;
        currentGold = (int)Math.Min((long)currentGold + amount, int.MaxValue);
        ProgressChanged?.Invoke();
    }

    public bool TrySpendGold(int amount)
    {
        if (amount < 0 || currentGold < amount) return false;
        if (amount == 0) return true;
        currentGold -= amount;
        ProgressChanged?.Invoke();
        return true;
    }

    public void RestoreProgress(int level, int xp, int gold)
    {
        currentLevel = Mathf.Clamp(level, 1, maxLevel);
        xpForLevelUp = RequiredXP(currentLevel);
        currentXP = currentLevel == maxLevel ? 0 : Mathf.Clamp(xp, 0, xpForLevelUp - 1);
        currentGold = Mathf.Max(0, gold);
        RefreshLevelText();
        LevelChanged?.Invoke(currentLevel);
        ProgressChanged?.Invoke();
    }

    // Called by the defeated unit when its health first reaches zero.
    public void GrantKillReward(GameObject defeated)
    {
        if (defeated == null || defeated == gameObject) return;

        TeamMember owner = GetComponent<TeamMember>();
        TeamMember targetMember = defeated.GetComponent<TeamMember>();
        Minion targetMinion = defeated.GetComponent<Minion>();
        if (owner == null || (targetMember == null && targetMinion == null)) return;
        if (targetMember != null && owner.team == targetMember.team) return;

        if (targetMinion != null && owner.team == targetMinion.Team) return;

        Vector2Int reward;
        if (targetMinion != null)
        {
            int gold = minionReward.x + targetMinion.WaveIndex;
            // Gold requires the last hit; nearby allied champions receive XP separately.
            reward = new Vector2Int(gold, 0);
        }
        else if (targetMember != null &&
                 (targetMember.IsChampionUnit || defeated.GetComponent<PlayerMovement>() != null ||
                  defeated.GetComponent<EnemyMovement>() != null))
        {
            Level_Gold enemyLevel = defeated.GetComponent<Level_Gold>();
            int difference = enemyLevel != null ? enemyLevel.currentLevel - currentLevel : 0;
            reward = new Vector2Int(Mathf.Clamp(championReward.x + difference * 25 + killStreak * 50, 0, 550),
                championReward.y + (enemyLevel != null ? enemyLevel.currentLevel * 10 : 0));
            killStreak++;
        }
        else return;

        AddGold(Mathf.Max(0, reward.x));
        Debug.Log($"[Level_Gold] {name} hạ {defeated.name}: +{Mathf.Max(0, reward.x)} vàng, +{Mathf.Max(0, reward.y)} XP.", this);
        AddXP(Mathf.Max(0, reward.y));
    }

    public static void GrantStructureReward(Team destroyedTeam, GameObject attacker, int gold, int xp)
    {
        if (destroyedTeam != Team.Blue && destroyedTeam != Team.Red) return;
        Team winner = destroyedTeam == Team.Blue ? Team.Red : Team.Blue;
        TeamMember attackerMember = attacker != null ? attacker.GetComponentInParent<TeamMember>() : null;
        Minion attackerMinion = attacker != null ? attacker.GetComponentInParent<Minion>() : null;
        Team attackerTeam = attackerMinion != null ? attackerMinion.Team :
            attackerMember != null ? attackerMember.team : Team.Neutral;
        if (attackerTeam != winner) return;

        foreach (Level_Gold ally in FindObjectsByType<Level_Gold>(FindObjectsSortMode.None))
        {
            TeamMember member = ally.GetComponent<TeamMember>();
            if (member == null || member.team != winner) continue;
            ally.AddGold(gold);
            ally.AddXP(xp);
        }
    }

    public static void GrantMinionExperience(Minion defeated)
    {
        if (defeated == null) return;
        int xp = Mathf.RoundToInt(40f * Mathf.Pow(1.05f,
            Mathf.FloorToInt(Time.timeSinceLevelLoad / 60f)));
        foreach (Level_Gold ally in FindObjectsByType<Level_Gold>(FindObjectsSortMode.None))
        {
            TeamMember member = ally.GetComponent<TeamMember>();
            if (member == null || member.team == Team.Neutral || member.team == defeated.Team ||
                member.CurrentHeart <= 0f ||
                !(member.IsChampionUnit || ally.GetComponent<PlayerMovement>() != null ||
                  ally.GetComponent<EnemyMovement>() != null)) continue;
            if (Vector2.Distance(ally.transform.position, defeated.transform.position) <= 8f)
                ally.AddXP(xp);
        }
    }

    private void OnEnable() => TeamMember.Died += ResetStreakOnDeath;
    private void OnDisable() => TeamMember.Died -= ResetStreakOnDeath;

    private void ResetStreakOnDeath(TeamMember victim, GameObject attacker)
    {
        if (victim != null && victim.gameObject == gameObject) killStreak = 0;
    }

    private int RequiredXP(int level)
    {
        if (level >= 1 && level <= XpToNextLevel.Length)
            return XpToNextLevel[level - 1];
        return (int)Math.Min((long)baseXPForLevelUp +
            (long)Mathf.Max(0, xpIncreasePerLevel) * (level - 1), int.MaxValue);
    }

    private void RefreshLevelText()
    {
        if (levelText != null) levelText.text = currentLevel.ToString();
    }

    private void PlayLevelUpAnimation()
    {
        TeamMember member = GetComponent<TeamMember>();
        if (member != null && member.CurrentHeart <= 0f)
        {
            Debug.LogWarning($"[Level_Gold] {name} lên cấp khi đang chết; bỏ qua animation LevelUp.", this);
            return;
        }

        Animator characterAnimator = GetComponent<Animator>();
        if (characterAnimator == null || characterAnimator.runtimeAnimatorController == null)
        {
            Debug.LogWarning($"[Level_Gold] {name} thiếu Animator hoặc controller cho hiệu ứng LevelUp.", this);
            return;
        }
        AnimationClip clip = null;
        foreach (AnimationClip candidate in characterAnimator.runtimeAnimatorController.animationClips)
            if (candidate != null && candidate.name == "LevelUp") { clip = candidate; break; }
        if (clip == null)
        {
            Debug.LogWarning($"[Level_Gold] Controller của {name} không có clip LevelUp.", this);
            return;
        }

        if (effectRenderer == null)
        {
            GameObject effect = new GameObject("LevelUpEffect");
            effect.transform.SetParent(transform, false);
            effectRenderer = effect.AddComponent<SpriteRenderer>();
            effectAnimator = effect.AddComponent<Animator>();
            SpriteRenderer characterRenderer = GetComponent<SpriteRenderer>();
            if (characterRenderer != null)
            {
                effectRenderer.sortingLayerID = characterRenderer.sortingLayerID;
                effectRenderer.sortingOrder = characterRenderer.sortingOrder + 1;
            }
        }

        if (effectRoutine != null) StopCoroutine(effectRoutine);
        if (effectGraph.IsValid()) effectGraph.Destroy();
        effectRenderer.enabled = true;
        effectGraph = PlayableGraph.Create("LevelUpEffect");
        AnimationPlayableOutput output = AnimationPlayableOutput.Create(effectGraph, "LevelUp", effectAnimator);
        output.SetSourcePlayable(AnimationClipPlayable.Create(effectGraph, clip));
        effectGraph.Play();
        effectRoutine = StartCoroutine(HideEffectAfter(clip.length));
    }

    private IEnumerator HideEffectAfter(float duration)
    {
        yield return new WaitForSeconds(duration);
        if (effectGraph.IsValid()) effectGraph.Destroy();
        if (effectRenderer != null) effectRenderer.enabled = false;
        effectRoutine = null;
    }

    private void OnDestroy()
    {
        if (effectGraph.IsValid()) effectGraph.Destroy();
    }
}
