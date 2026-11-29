using UnityEngine;

/// <summary>
/// Viên đạn dùng chung cho đánh thường, E (đạn nhỏ) và Q (đạn to).
/// Prefab cần: Collider2D (Is Trigger) + Rigidbody2D (Kinematic).
/// Đạn to của Q chỉ là prefab khác (scale lớn hơn) dùng cùng script này.
/// </summary>
public class Bullet : MonoBehaviour
{
    [SerializeField] private float speed = 10f;
    [SerializeField] private float lifeTime = 3f;
    [SerializeField] private bool destroyOnHit = true;
    [SerializeField] private Vector3 damagePopupOffset = new Vector3(0f, 0.8f, 0f);
    [SerializeField] private Animator animator;

    private const string FlightState = "BulletFlight";
    private const string ImpactState = "BulletImpact";

    private float damage;
    private float elapsed;
    private float flightAt;
    private bool impactPlaying;
    private bool flightPlaying;
    private TeamMember owner;
    private Transform target;           // null = bay thẳng theo direction
    private Collider2D targetCollider;  // Collider của mục tiêu, dùng làm điểm nhắm
    private Vector2 direction;

    // true = hiện số sát thương khi trúng (FootSoldier gán true cho đạn của Player).
    public bool ShowDamagePopup { get; set; }

    private void Awake()
    {
        if (animator == null) animator = GetComponent<Animator>();
    }

    // Điểm nhắm = tâm collider của mục tiêu. Không có collider thì dùng gốc object.
    public static Vector2 GetAimPoint(Transform t)
    {
        if (t == null) return Vector2.zero;

        ARAMCombatStructure structure = t.GetComponent<ARAMCombatStructure>();
        Collider2D c = structure != null ? structure.BodyCollider : t.GetComponentInChildren<Collider2D>();
        return c != null ? (Vector2)c.bounds.center : (Vector2)t.position;
    }

    public void Init(TeamMember owner, float damage, Vector2 direction, Transform target = null)
    {
        this.owner = owner;
        this.damage = damage;
        this.direction = direction.sqrMagnitude > 0.0001f ? direction.normalized : Vector2.right;
        this.target = target;
        ARAMCombatStructure structure = target != null ? target.GetComponent<ARAMCombatStructure>() : null;
        targetCollider = structure != null ? structure.BodyCollider :
            (target != null ? target.GetComponentInChildren<Collider2D>() : null);

        transform.right = this.direction;
        elapsed = 0f;
        impactPlaying = false;
        PlayFlight();
    }

    private void Update()
    {
        if (impactPlaying) return;
        elapsed += Time.deltaTime;
        if (elapsed >= lifeTime) { Destroy(gameObject); return; }
        if (!flightPlaying && elapsed >= flightAt) PlayFlight();

        // Nếu mục tiêu đã chết (bị Destroy) thì target == null -> bay tiếp theo hướng cuối cùng.
        if (target != null)
        {
            Vector2 aimPoint = targetCollider != null ? (Vector2)targetCollider.bounds.center : (Vector2)target.position;
            Vector2 toTarget = aimPoint - (Vector2)transform.position;
            if (toTarget.sqrMagnitude > 0.0001f)
                direction = toTarget.normalized;
        }

        transform.position += (Vector3)(direction * speed * Time.deltaTime);
        transform.right = direction;
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (owner == null || impactPlaying) return;

        // Structures use their own health / invulnerability progression, not TeamMember.
        ARAMCombatStructure structure = other.GetComponentInParent<ARAMCombatStructure>();
        if (structure != null)
        {
            if (other != structure.BodyCollider) return;
            if (structure.isDestroyed || structure.isInvulnerable ||
                structure.team == (owner.team == Team.Blue ? ARAMCombatStructure.Team.Blue : ARAMCombatStructure.Team.Red)) return;
            if (target != null && structure.transform != target &&
                !structure.transform.IsChildOf(target)) return;
            structure.TakeDamage(damage);
            OnValidHit();
            return;
        }

        // Xác định nạn nhân: Minion hoặc TeamMember (giống cách BladeAssasin xử lý).
        Minion minion = other.GetComponentInParent<Minion>();
        TeamMember member = null;
        Transform victimRoot;

        if (minion != null)
        {
            if (!minion.isActiveAndEnabled || minion.Team == owner.team) return;
            victimRoot = minion.transform;
        }
        else
        {
            member = other.GetComponentInParent<TeamMember>();
            if (member == null || member == owner || !member.isActiveAndEnabled ||
                member.CurrentHeart <= 0f || !owner.IsEnemy(member)) return;
            victimRoot = member.transform;
        }

        // Nếu đạn có mục tiêu cụ thể (đạn đuổi) thì chỉ trúng đúng mục tiêu đó.
        if (target != null && victimRoot != target && !victimRoot.IsChildOf(target)) return;

        // Lưu vị trí trước khi gây sát thương, vì nạn nhân có thể bị Destroy ngay sau TakeDamage.
        Vector3 popupPosition = victimRoot.position + damagePopupOffset;

        // Gọi TakeDamage trực tiếp với (sát thương, người gây sát thương), như BladeAssasin.
        if (minion != null) minion.TakeDamage(damage, owner.gameObject);
        else member.TakeDamage(damage, owner.gameObject);

        if (ShowDamagePopup)
            DamagePopup.Create(popupPosition, damage);

        OnValidHit();
    }

    private void OnValidHit()
    {
        if (impactPlaying) return;
        float impactLength = PlayAnimation(ImpactState);
        if (!destroyOnHit)
        {
            flightPlaying = false;
            flightAt = elapsed + impactLength;
            return;
        }

        impactPlaying = true;
        foreach (Collider2D collider in GetComponents<Collider2D>())
            collider.enabled = false;
        Rigidbody2D body = GetComponent<Rigidbody2D>();
        if (body != null) body.simulated = false;
        Destroy(gameObject, impactLength > 0f ? impactLength : 0f);
    }

    private void PlayFlight()
    {
        PlayAnimation(FlightState);
        flightPlaying = true;
    }

    private float PlayAnimation(string state)
    {
        if (animator == null || animator.runtimeAnimatorController == null ||
            !animator.HasState(0, Animator.StringToHash("Base Layer." + state))) return 0f;

        animator.Play("Base Layer." + state, 0, 0f);
        foreach (AnimationClip clip in animator.runtimeAnimatorController.animationClips)
            if (clip != null && clip.name == state)
                return clip.length / Mathf.Max(0.01f, animator.speed);
        return 0f;
    }
}
