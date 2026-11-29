using UnityEngine;
using Unity.Cinemachine;

public class SpawnArea : MonoBehaviour
{
    public static GameObject SpawnedPlayer { get; private set; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetSpawnedPlayer() { SpawnedPlayer = null; }
    [SerializeField] private GameObject fallbackPlayerPrefab;
    [SerializeField] private CinemachineCamera cmCamera;
    [SerializeField, Min(0f)] private float healPercentPerSecond = 0.1f;
    private SpriteRenderer healingVisual;

    private void Awake()
    {
        healingVisual = GetComponent<SpriteRenderer>();
    }

    private void FixedUpdate()
    {
        if (healingVisual == null || healingVisual.sprite == null || healPercentPerSecond <= 0f) return;
        TeamMember spawnTeam = GetComponent<TeamMember>();
        if (spawnTeam == null) return;

        foreach (TeamMember champion in FindObjectsByType<TeamMember>(FindObjectsSortMode.None))
        {
            if ((champion.GetComponent<PlayerMovement>() == null && champion.GetComponent<EnemyMovement>() == null) ||
                champion.team != spawnTeam.team || champion.CurrentHeart <= 0f) continue;
            Vector3 feet = champion.transform.position;
            Collider2D body = champion.GetComponent<Collider2D>();
            if (body != null && body.enabled) feet.y = body.bounds.min.y;
            Bounds area = healingVisual.bounds;
            if (feet.x < area.min.x || feet.x > area.max.x ||
                feet.y < area.min.y || feet.y > area.max.y) continue;
            Stat stat = champion.GetComponent<Stat>();
            if (stat != null) champion.Heal(stat.Heart * healPercentPerSecond * Time.fixedDeltaTime);
        }
    }

    private void Start()
    {
        TeamMember spawnTeam = GetComponent<TeamMember>();
        if (spawnTeam == null) return;

        ChampionData picked = ChampSelectResult.PickedChampion;
        if (picked != null && spawnTeam.team != ChampSelectResult.PickedTeam) return;
        if (picked == null && spawnTeam.team != Team.Blue) return;

        GameObject prefab = picked != null ? picked.playerPrefab : fallbackPlayerPrefab;
        if (prefab == null)
        {
            Debug.LogError("SpawnArea chưa có prefab của tướng đã chọn hoặc prefab dự phòng.", this);
            return;
        }

        if (SpawnedPlayer != null)
        {
            Debug.LogWarning("Player already spawned; skipping duplicate SpawnArea spawn.", this);
            return;
        }
        GameObject player = Instantiate(prefab, transform.position, Quaternion.identity);
        SpawnedPlayer = player;
        if (player.GetComponent<SpriteRenderer>() != null && player.GetComponent<WorldYSort>() == null)
            player.AddComponent<WorldYSort>();
        TeamMember member = player.GetComponent<TeamMember>();
        if (member != null) member.team = spawnTeam.team;
        if (player.GetComponent<PlayerMovement>() == null)
            player.AddComponent<PlayerMovement>();
        PlaceFeet(player.transform);
        if (cmCamera != null) cmCamera.Follow = player.transform;
    }

    public static SpawnArea FindFor(Team team)
    {
        foreach (SpawnArea spawn in FindObjectsByType<SpawnArea>(FindObjectsSortMode.None))
        {
            TeamMember member = spawn.GetComponent<TeamMember>();
            if (member != null && member.team == team) return spawn;
        }
        return null;
    }

    public void PlaceFeet(Transform character)
    {
        if (character == null) return;
        Rigidbody2D body = character.GetComponent<Rigidbody2D>();
        if (body != null) body.linearVelocity = Vector2.zero;

        SpriteRenderer sprite = character.GetComponent<SpriteRenderer>();
        Collider2D collider = character.GetComponent<Collider2D>();
        float feetY = collider != null ? collider.bounds.min.y :
            sprite != null ? sprite.bounds.min.y : character.position.y;
        Vector3 destination = character.position;
        destination.x += transform.position.x - character.position.x;
        destination.y += transform.position.y - feetY;
        character.position = destination;
        if (body != null) body.position = destination;
    }
}
