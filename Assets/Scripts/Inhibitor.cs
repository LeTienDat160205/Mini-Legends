using UnityEngine;

public class Inhibitor : MonoBehaviour
{
    [SerializeField] private ARAMCombatStructure structure;
    [SerializeField] private Stat stat;
    [SerializeField] private Animator animator;
    [SerializeField] private TurretProjectile bulletPrefab;
    [SerializeField] private Transform firePoint;
    [SerializeField, Min(0.1f)] private float shotRadius = 5f;
    [SerializeField, Min(0.1f)] private float visibleRadius = 6f;
    [SerializeField] private SpriteRenderer shotAreaVisual;
    [SerializeField, Min(0.1f)] private float championAggroDuration = 3f;

    private Component currentTarget;
    private TeamMember aggressor;
    private float aggressorUntil;
    private float nextAttackTime;

    private Team OwnerTeam => structure.team == ARAMCombatStructure.Team.Blue ? Team.Blue : Team.Red;

    private void Awake()
    {
        if (structure == null) structure = GetComponent<ARAMCombatStructure>();
        if (stat == null) stat = GetComponent<Stat>();
        if (animator == null) animator = GetComponent<Animator>();
        if (firePoint == null) firePoint = transform.Find("FirePoint");
        if (shotAreaVisual == null)
            shotAreaVisual = transform.Find("ShotArea/ShotAreaVisual")?.GetComponent<SpriteRenderer>();
        if (shotAreaVisual == null)
        {
            foreach (SpriteRenderer renderer in GetComponentsInChildren<SpriteRenderer>(true))
                if (renderer.name == "ShotAreaVisual") { shotAreaVisual = renderer; break; }
        }
        if (shotAreaVisual == null)
        {
            foreach (CombatDrone turret in FindObjectsByType<CombatDrone>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                foreach (SpriteRenderer renderer in turret.GetComponentsInChildren<SpriteRenderer>(true))
                {
                    if (renderer.name != "ShotAreaVisual" || renderer.sprite == null) continue;
                    GameObject ring = new GameObject("ShotAreaVisual");
                    ring.transform.SetParent(transform, false);
                    shotAreaVisual = ring.AddComponent<SpriteRenderer>();
                    shotAreaVisual.sprite = renderer.sprite;
                    shotAreaVisual.color = renderer.color;
                    shotAreaVisual.sortingLayerID = renderer.sortingLayerID;
                    shotAreaVisual.sortingOrder = renderer.sortingOrder;
                    float spriteRadius = renderer.sprite.bounds.extents.x;
                    if (spriteRadius > 0f && Mathf.Abs(transform.lossyScale.x) > 0.001f)
                        ring.transform.localScale = Vector3.one * (shotRadius / (spriteRadius * Mathf.Abs(transform.lossyScale.x)));
                    break;
                }
                if (shotAreaVisual != null) break;
            }
        }
        if (shotAreaVisual != null) shotAreaVisual.enabled = false;
    }

    private void Update()
    {
        if (structure == null || structure.structureType != ARAMCombatStructure.StructureType.Inhibitor || structure.isDestroyed)
        {
            if (shotAreaVisual != null) shotAreaVisual.enabled = false;
            currentTarget = null;
            return;
        }
        if (shotAreaVisual != null) shotAreaVisual.enabled = HasEnemyChampionNearby();
        if (Time.time >= nextAttackTime) Attack();
    }

    private bool IsEnemyChampion(TeamMember member)
    {
        return member != null && member.isActiveAndEnabled && member.CurrentHeart > 0f &&
            member.team != OwnerTeam && member.team != Team.Neutral &&
            ((member.GetComponent<PlayerMovement>()?.isActiveAndEnabled ?? false) ||
             (member.GetComponent<EnemyMovement>()?.isActiveAndEnabled ?? false));
    }

    private bool InRange(Component target, float radius)
    {
        return target != null && target.gameObject.activeInHierarchy &&
            Vector2.Distance(transform.position, target.transform.position) <= radius;
    }

    private bool HasEnemyChampionNearby()
    {
        foreach (Collider2D hit in Physics2D.OverlapCircleAll(transform.position, visibleRadius))
            if (IsEnemyChampion(hit.GetComponentInParent<TeamMember>())) return true;
        return false;
    }

    private bool IsTargetAlive(Component target)
    {
        if (!InRange(target, shotRadius)) return false;
        Minion minion = target as Minion;
        if (minion != null) return minion.isActiveAndEnabled && minion.Team != OwnerTeam;
        return IsEnemyChampion(target as TeamMember);
    }

    private Component FindEnemy()
    {
        Component nearestMinion = null;
        Component nearestChampion = null;
        float minionDistance = float.MaxValue;
        float championDistance = float.MaxValue;
        foreach (Collider2D hit in Physics2D.OverlapCircleAll(transform.position, shotRadius))
        {
            if (!hit.enabled) continue;
            Minion minion = hit.GetComponentInParent<Minion>();
            TeamMember champion = minion == null ? hit.GetComponentInParent<TeamMember>() : null;
            float distance = Vector2.Distance(transform.position, hit.bounds.center);
            if (minion != null && minion.isActiveAndEnabled && minion.Team != OwnerTeam && distance < minionDistance)
            {
                nearestMinion = minion;
                minionDistance = distance;
            }
            else if (IsEnemyChampion(champion) && distance < championDistance)
            {
                nearestChampion = champion;
                championDistance = distance;
            }
        }
        return nearestMinion != null ? nearestMinion : nearestChampion;
    }

    public void OnAllyChampionDamaged(TeamMember victim, TeamMember attacker)
    {
        if (structure == null || structure.isDestroyed || victim == null || attacker == null ||
            victim.team != OwnerTeam || !IsEnemyChampion(attacker) ||
            !InRange(victim, shotRadius) || !InRange(attacker, shotRadius)) return;
        aggressor = attacker;
        aggressorUntil = Time.time + Mathf.Max(0.1f, championAggroDuration);
        currentTarget = attacker;
    }

    public void Attack()
    {
        if (structure == null || structure.isDestroyed || Time.time < nextAttackTime) return;
        if (aggressor != null && (Time.time >= aggressorUntil || !IsTargetAlive(aggressor)))
        {
            if (currentTarget == aggressor) currentTarget = null;
            aggressor = null;
        }
        if (!IsTargetAlive(currentTarget)) currentTarget = null;
        if (aggressor == null && currentTarget is TeamMember)
        {
            Component preferred = FindEnemy();
            if (preferred is Minion) currentTarget = preferred;
        }
        if (currentTarget == null) currentTarget = FindEnemy();
        if (currentTarget == null || bulletPrefab == null) return;

        Vector3 spawn = firePoint != null ? firePoint.position : transform.position;
        Vector2 direction = currentTarget.transform.position - spawn;
        if (animator != null)
        {
            direction.Normalize();
            animator.SetFloat("AttackX", direction.x);
            animator.SetFloat("AttackY", direction.y);
            animator.SetFloat("LastMoveX", direction.x);
            animator.SetFloat("LastMoveY", direction.y);
            animator.SetTrigger("Attack");
        }
        TurretProjectile bullet = Instantiate(bulletPrefab, spawn, Quaternion.identity);
        float damage = stat != null ? stat.Attack : 800f;
        if (currentTarget is TeamMember champion && IsEnemyChampion(champion))
            damage = 1500f;
        bullet.Init(OwnerTeam, currentTarget, damage);
        nextAttackTime = Time.time + 1f / Mathf.Max(0.01f, stat != null ? stat.AttackSpeed : 1f);
    }
}
