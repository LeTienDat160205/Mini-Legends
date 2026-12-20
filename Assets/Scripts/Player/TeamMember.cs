using UnityEngine;

public enum Team
{
    Neutral, // Quái rừng, mục tiêu trung lập
    Blue,    // Phe Xanh
    Red      // Phe Đỏ
}

public class TeamMember : MonoBehaviour
{
    public event System.Action<float> Damaged;

    // Báo khi một TƯỚNG chết: (người chết, vật gây sát thương cuối cùng - có thể null). Scoreboard dùng để đếm hạ gục / bị hạ gục.
    public static event System.Action<TeamMember, GameObject> Died;

    private Stat stat;
    private float currentHeart;
    private HealthBar healthBar;
    private Animator animator;
    private PlayerMovement playerMovement;
    private BladeAssasin bladeAssasin;
    private EnemyMovement enemyMovement;
    private FootSoldier footSoldier;
    private GoblinScout goblinScout;
    private Collider2D bodyCollider;
    [SerializeField] private float respawnDelay = 5f;

    [SerializeField] private bool aiControlled;
    public void SetAIControlled(bool value) { aiControlled = value; }

    public Team team;

    [Header("Tuong (champion)")]
    [Tooltip("Tick cho moi tuong (ke ca tuong moi) de duoc tinh diem ha guc va hien trong KillFeed")]
    [SerializeField] private bool isChampion;
    [Tooltip("Avatar hien trong thong bao ha guc (KillFeed)")]
    [SerializeField] private Sprite killFeedAvatar;

    public bool IsChampionUnit => isChampion;
    public Sprite KillFeedAvatar => killFeedAvatar;

    // Nexus / Inhibitor: máu và sát thương nằm ở ARAMCombatStructure (Nexus -> Nexus.cs).
    // TeamMember chỉ làm "cổng" để người chơi/AI nhận ra đây là mục tiêu và chuyển sát thương đi.
    private ARAMCombatStructure structure;
    private bool forwardsToStructure;
    private Nexus nexus; // chỉ có giá trị khi đối tượng này là Nexus: thanh máu lấy từ Nexus.cs

    // Với Nexus/Inhibitor: còn sống thì luôn > 0 để người chơi/AI chọn làm mục tiêu
    public float CurrentHeart => forwardsToStructure
        ? (structure.isDestroyed ? 0f : 1f)
        : currentHeart;

    public void ApplyLevelUpHeart(float addedMaxHeart)
    {
        if (currentHeart > 0f && addedMaxHeart > 0f)
            currentHeart = Mathf.Min(stat != null ? stat.Heart : currentHeart + addedMaxHeart,
                currentHeart + addedMaxHeart);
        RefreshHealthBar();
    }

    public void Heal(float amount)
    {
        if (amount <= 0f || currentHeart <= 0f || forwardsToStructure || stat == null) return;
        float healedHeart = Mathf.Min(stat.Heart, currentHeart + amount);
        if (healedHeart <= currentHeart) return;
        currentHeart = healedHeart;
        RefreshHealthBar();
    }

    public void RestoreHealth(float value)
    {
        if (forwardsToStructure) return;
        currentHeart = Mathf.Clamp(value, 0f, stat != null ? stat.Heart : value);
        if (currentHeart <= 0f && (playerMovement != null || enemyMovement != null))
        {
            // Resume dead champions at spawn instead of leaving an untracked respawn timer.
            Respawn();
            return;
        }
        RefreshHealthBar();
    }

    private void Awake()
    {
        stat = GetComponent<Stat>();
        animator = GetComponent<Animator>();
        playerMovement = GetComponent<PlayerMovement>();
        bladeAssasin = GetComponent<BladeAssasin>();
        enemyMovement = GetComponent<EnemyMovement>();
        footSoldier = GetComponent<FootSoldier>();
        goblinScout = GetComponent<GoblinScout>();
        foreach (Collider2D candidate in GetComponents<Collider2D>())
            if (!candidate.isTrigger) { bodyCollider = candidate; break; }

        structure = GetComponent<ARAMCombatStructure>();
        forwardsToStructure = structure != null &&
            (structure.structureType == ARAMCombatStructure.StructureType.Nexus ||
             structure.structureType == ARAMCombatStructure.StructureType.Inhibitor);
        // Đồng bộ phe từ ARAMCombatStructure, không cần đặt tay trong Inspector
        if (forwardsToStructure)
            team = structure.team == ARAMCombatStructure.Team.Blue ? Team.Blue : Team.Red;
        if (forwardsToStructure && structure.structureType == ARAMCombatStructure.StructureType.Nexus)
            nexus = GetComponent<Nexus>();

        currentHeart = stat != null ? stat.Heart : 0f;
        healthBar = GetComponentInChildren<HealthBar>(true);
        if (healthBar != null) healthBar.SetTarget(transform);
        RefreshHealthBar();
    }

    private void OnEnable()
    {
        if (nexus != null) nexus.HealthChanged += OnNexusHealthChanged;
        if (forwardsToStructure && structure != null &&
            structure.structureType == ARAMCombatStructure.StructureType.Inhibitor)
            structure.HealthChanged += OnInhibitorHealthChanged;
    }

    private void OnDisable()
    {
        if (nexus != null) nexus.HealthChanged -= OnNexusHealthChanged;
        if (structure != null) structure.HealthChanged -= OnInhibitorHealthChanged;
    }

    private void Start()
    {
        // Nexus.Awake có thể chạy sau TeamMember.Awake, nên cập nhật lại thanh máu ở Start
        RefreshHealthBar();
    }

    private void OnNexusHealthChanged(float current, float max)
    {
        RefreshHealthBar();
    }

    private void OnInhibitorHealthChanged(float current, float max)
    {
        RefreshHealthBar();
    }

    public void TakeDamage(float damage)
    {
        TakeDamage(damage, null);
    }

    public void TakeDamage(float damage, GameObject attacker)
    {
        // Turret health lives here, so direct hits must honor structure protection.
        if (structure != null && structure.structureType == ARAMCombatStructure.StructureType.Turret &&
            structure.isInvulnerable) return;
        // Nexus / Inhibitor: chuyển hết sang ARAMCombatStructure
        // (tự xử lý bất tử, trừ máu, và gọi màn hình EndGame với Nexus).
        if (forwardsToStructure)
        {
            structure.TakeDamage(damage, attacker);
            return;
        }

        if (damage <= 0f || currentHeart <= 0f) return;

        if (attacker != null && (isChampion || playerMovement != null || enemyMovement != null))
        {
            TeamMember attackingChampion = attacker.GetComponentInParent<TeamMember>();
            if (attackingChampion != null && attackingChampion != this &&
                attackingChampion.team != team &&
                (attackingChampion.IsChampionUnit || attackingChampion.GetComponent<PlayerMovement>() != null ||
                 attackingChampion.GetComponent<EnemyMovement>() != null))
            {
                foreach (CombatDrone turret in FindObjectsByType<CombatDrone>(FindObjectsSortMode.None))
                    turret.OnAllyChampionDamaged(this, attackingChampion);
                foreach (Inhibitor inhibitor in FindObjectsByType<Inhibitor>(FindObjectsSortMode.None))
                    inhibitor.OnAllyChampionDamaged(this, attackingChampion);
            }
        }

        // Giáp (gốc + cấp + trang bị + buff) giảm sát thương theo phần trăm: giáp 300 = giảm 50%.
        if (stat != null) damage *= 300f / (300f + stat.Defend);
        Damaged?.Invoke(damage);
        currentHeart = Mathf.Max(0f, currentHeart - damage);
        RefreshHealthBar();

        if (currentHeart <= 0f)
        {
            if (structure != null && structure.structureType == ARAMCombatStructure.StructureType.Turret)
            {
                bool second = name.Contains("(1)");
                Level_Gold.GrantStructureReward(team, attacker,
                    second ? 100 : 80, second ? 250 : 150);
            }
            if (attacker != null)
                attacker.GetComponentInParent<Level_Gold>()?.GrantKillReward(gameObject);

            // Cộng tỉ số: chỉ tính khi TƯỚNG hạ TƯỚNG phe địch (lính, trụ, nexus không tính)
            ScoreManager.RegisterChampionKill(attacker, this);

            if (playerMovement == null) playerMovement = GetComponent<PlayerMovement>();
            if (enemyMovement == null) enemyMovement = GetComponent<EnemyMovement>();
            if (playerMovement != null || enemyMovement != null)
            {
                Died?.Invoke(this, attacker);

                if (!aiControlled && playerMovement != null && playerMovement.enabled)
                    MatchAnnouncerAudio.Instance?.PlayPlayerDeath();
                if (playerMovement != null) playerMovement.enabled = false;
                if (enemyMovement != null) enemyMovement.enabled = false;
                if (bladeAssasin != null) bladeAssasin.enabled = false;
                if (footSoldier != null) footSoldier.enabled = false;
                if (goblinScout != null) goblinScout.enabled = false;
                if (bodyCollider != null) bodyCollider.enabled = false;
                Rigidbody2D body = GetComponent<Rigidbody2D>();
                if (body != null) body.linearVelocity = Vector2.zero;
                if (animator != null)
                {
                    animator.ResetTrigger("Attack");
                    animator.ResetTrigger("AttackE");
                    animator.ResetTrigger("AttackQ");
                    animator.SetBool("IsDead", true);
                    animator.Play("Base Layer.Dead", 0, 0f);
                }
                var inventory = SpawnArea.SpawnedPlayer == gameObject
                    ? FindFirstObjectByType<InventoryHUD>(FindObjectsInactive.Include) : null;
                float reviveDelay = 0f;
                bool revive = inventory != null && inventory.TryConsumeRevive(out reviveDelay);
                respawnRoutine = StartCoroutine(RespawnAfterDelay(revive ? reviveDelay : respawnDelay, revive));
            }
            else
            {
                if (name.StartsWith("Turret_"))
                    MatchAnnouncerAudio.Instance?.PlayTurretDestroyed();
                gameObject.SetActive(false);
            }
        }
    }

    private Coroutine respawnRoutine;

    public bool TryActivate(ItemTier tier)
    {
        if (!tier.canActive || !stat || !isActiveAndEnabled) return false;
        if (currentHeart <= 0 || tier.activeValue <= 0) return false;
        switch (tier.activeEffect)
        {
            case ItemActiveEffect.Heal:
                if (currentHeart >= stat.Heart) return false;
                Heal(tier.activeValue);
                return true;
            case ItemActiveEffect.ArmorBoost:
            case ItemActiveEffect.AttackSpeedBoost:
            case ItemActiveEffect.AllStatsBoost:
                StartCoroutine(TemporaryBuff(tier));
                return true;
            default: return false;
        }
    }

    private System.Collections.IEnumerator TemporaryBuff(ItemTier tier)
    {
        SetBuff(tier.activeEffect, tier.activeValue);
        yield return new WaitForSeconds(tier.activeDuration);
        SetBuff(tier.activeEffect, 0f);
    }

    private void SetBuff(ItemActiveEffect effect, float value)
    {
        float previous = stat.Heart;
        stat.SetItemBuff(effect, value);
        if (effect == ItemActiveEffect.AllStatsBoost && previous > 0)
        {
            currentHeart = Mathf.Min(stat.Heart, currentHeart * (stat.Heart / previous));
            RefreshHealthBar();
        }
    }

    private System.Collections.IEnumerator RespawnAfterDelay(float delay, bool inPlace)
    {
        yield return new WaitForSeconds(delay);
        respawnRoutine = null;
        FinishRespawn(inPlace);
    }

    public void Respawn()
    {
        if (respawnRoutine != null) StopCoroutine(respawnRoutine);
        respawnRoutine = null;
        FinishRespawn(false);
    }

    private System.Collections.IEnumerator Appear()
    {
        var sprite = GetComponent<SpriteRenderer>();
        if (!sprite) yield break;
        Color normal = sprite.color;
        for (float t = 0; t < 0.4f; t += Time.deltaTime)
        {
            sprite.color = Color.Lerp(new Color(0.5f, 1f, 1f, 0.15f), normal, t / 0.4f);
            yield return null;
        }
        sprite.color = normal;
    }

    private void FinishRespawn(bool inPlace)
    {
        if (playerMovement == null) playerMovement = GetComponent<PlayerMovement>();
        if (!inPlace)
        {
            SpawnArea spawn = SpawnArea.FindFor(team);
            if (spawn != null) spawn.PlaceFeet(transform);
        }
        else StartCoroutine(Appear());
        currentHeart = stat != null ? stat.Heart : 0f;
        if (animator != null)
        {
            animator.SetBool("IsDead", false);
            animator.Play("Base Layer.Idle", 0, 0f);
        }
        if (bodyCollider != null) bodyCollider.enabled = true;
        if (playerMovement != null) playerMovement.enabled = !aiControlled;
        if (enemyMovement != null) enemyMovement.enabled = aiControlled;
        if (bladeAssasin != null) bladeAssasin.enabled = true;
        if (footSoldier != null) footSoldier.enabled = true;
        if (goblinScout != null) goblinScout.enabled = true;
        RefreshHealthBar();
    }

    private void RefreshHealthBar()
    {
        if (healthBar == null) return;

        // Nexus: hiển thị máu của Nexus.cs, không dùng máu từ Stat
        if (nexus != null)
            healthBar.UpdateBar(nexus.CurrentHealth, nexus.MaxHealth);
        else if (forwardsToStructure && structure != null &&
                 structure.structureType == ARAMCombatStructure.StructureType.Inhibitor)
            healthBar.UpdateBar(structure.CurrentHealth, structure.maxHealth);
        else
            healthBar.UpdateBar(currentHeart, stat != null ? stat.Heart : 0f);
    }

    // kiểm tra nhanh xem đối tượng khác có phải kẻ địch không
    public bool IsEnemy(TeamMember other)
    {
        if (other == null) return false;
        // Quái Neutral là kẻ địch của cả 2 phe
        return this.team != other.team;
    }

    public bool IsAlly(TeamMember other)
    {
        if (other == null) return false;
        return this.team == other.team;
    }
}
