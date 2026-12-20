using UnityEngine;
using UnityEngine.UI;

public class Teleport : MonoBehaviour
{
    [SerializeField] private TeamMember teamMember;
    [SerializeField] private Rigidbody2D body;
    [SerializeField] private Slider teleportProcessBar;
    [SerializeField] private float castDuration = 5f;
    [SerializeField] private float barOffsetBelowFeet = 0.35f;
    private Coroutine castRoutine;
    public bool IsCasting => castRoutine != null;
    private Vector3 castStartPosition;

    private void Awake()
    {
        if (teamMember == null) teamMember = GetComponent<TeamMember>();
        if (body == null) body = GetComponent<Rigidbody2D>();
        if (teleportProcessBar == null)
        {
            foreach (Slider slider in GetComponentsInChildren<Slider>(true))
                if (slider.name == "TeleportProcessBar") { teleportProcessBar = slider; break; }
        }
        ResetBar();
    }

    private void OnEnable()
    {
        if (teamMember == null) teamMember = GetComponent<TeamMember>();
        if (teamMember != null) teamMember.Damaged += OnDamaged;
    }

    private void OnDisable()
    {
        if (teamMember != null) teamMember.Damaged -= OnDamaged;
        CancelTeleport();
    }

    private void Update()
    {
        bool isPlayer = SpawnArea.SpawnedPlayer == gameObject;
        if (castRoutine != null && ((isPlayer && !HotkeysSettings.UseMouseMovement &&
            !HotkeysSettings.IsMenuOpen && PlayerMovement.ReadWasdInput().sqrMagnitude > 0f) ||
            (transform.position - castStartPosition).sqrMagnitude > 0.0001f))
            CancelTeleport();

        if (isPlayer && HotkeysSettings.Pressed(HotkeysSettings.Recall))
            TeleportToSpawn();

    }

    private void LateUpdate()
    {
        if (teleportProcessBar == null) return;
        Canvas canvas = teleportProcessBar.GetComponentInParent<Canvas>();
        if (canvas == null) return;

        Collider2D collider = GetComponent<Collider2D>();
        SpriteRenderer sprite = GetComponent<SpriteRenderer>();
        float feetY = collider != null ? collider.bounds.min.y :
            sprite != null ? sprite.bounds.min.y : transform.position.y;
        Vector3 worldPoint = new Vector3(transform.position.x, feetY - barOffsetBelowFeet, transform.position.z);

        if (canvas.renderMode == RenderMode.WorldSpace)
        {
            teleportProcessBar.transform.position = worldPoint;
            return;
        }

        Camera camera = Camera.main;
        RectTransform barRect = teleportProcessBar.transform as RectTransform;
        RectTransform canvasRect = canvas.transform as RectTransform;
        if (camera == null || barRect == null || canvasRect == null) return;
        Vector3 screenPoint = camera.WorldToScreenPoint(worldPoint);
        if (screenPoint.z <= 0f) return;
        Camera uiCamera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
        if (RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect, screenPoint, uiCamera, out Vector2 point))
            barRect.position = canvasRect.TransformPoint(point);
    }

    public void TeleportToSpawn()
    {
        if (castRoutine != null || teamMember == null || teamMember.team == Team.Neutral || teamMember.CurrentHeart <= 0f) return;

        SpawnArea spawn = SpawnArea.FindFor(teamMember.team);
        if (spawn != null)
        {
            if (teleportProcessBar == null) CreateProcessBar();
            castStartPosition = transform.position;
            castRoutine = StartCoroutine(CastTeleport(spawn));
            return;
        }

        Debug.LogWarning($"Không tìm thấy SpawnArea cho team {teamMember.team}.", this);
    }

    private System.Collections.IEnumerator CastTeleport(SpawnArea spawn)
    {
        float elapsed = 0f;
        if (teleportProcessBar != null)
        {
            teleportProcessBar.minValue = 0f;
            teleportProcessBar.maxValue = 1f;
            teleportProcessBar.value = 0f;
            teleportProcessBar.gameObject.SetActive(true);
        }
        while (elapsed < castDuration)
        {
            elapsed += Time.deltaTime;
            if (teleportProcessBar != null)
                teleportProcessBar.value = Mathf.Clamp01(elapsed / Mathf.Max(0.01f, castDuration));
            yield return null;
        }
        castRoutine = null;
        ResetBar();
        if (spawn != null) spawn.PlaceFeet(transform);
    }

    private void OnDamaged(float damage) => CancelTeleport();

    private void CancelTeleport()
    {
        if (castRoutine != null) StopCoroutine(castRoutine);
        castRoutine = null;
        ResetBar();
    }

    private void ResetBar()
    {
        if (teleportProcessBar == null) return;
        teleportProcessBar.value = 0f;
        teleportProcessBar.gameObject.SetActive(false);
    }

    private void CreateProcessBar()
    {
        GameObject canvasObject = new GameObject("TeleportCanvas", typeof(RectTransform), typeof(Canvas));
        canvasObject.transform.SetParent(transform, false);
        Canvas canvas = canvasObject.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;
        canvas.sortingOrder = 200;
        RectTransform canvasRect = canvasObject.GetComponent<RectTransform>();
        canvasRect.sizeDelta = new Vector2(120f, 14f);
        canvasRect.localScale = Vector3.one * 0.01f;

        GameObject barObject = new GameObject("TeleportProcessBar", typeof(RectTransform), typeof(Image), typeof(Slider));
        barObject.transform.SetParent(canvasObject.transform, false);
        RectTransform barRect = barObject.GetComponent<RectTransform>();
        barRect.anchorMin = Vector2.zero;
        barRect.anchorMax = Vector2.one;
        barRect.offsetMin = Vector2.zero;
        barRect.offsetMax = Vector2.zero;
        barObject.GetComponent<Image>().color = new Color(0.08f, 0.1f, 0.16f, 0.9f);

        GameObject fillObject = new GameObject("Fill", typeof(RectTransform), typeof(Image));
        fillObject.transform.SetParent(barObject.transform, false);
        RectTransform fillRect = fillObject.GetComponent<RectTransform>();
        fillRect.anchorMin = Vector2.zero;
        fillRect.anchorMax = Vector2.one;
        fillRect.offsetMin = new Vector2(2f, 2f);
        fillRect.offsetMax = new Vector2(-2f, -2f);
        fillObject.GetComponent<Image>().color = new Color(0.3f, 0.75f, 1f, 1f);

        teleportProcessBar = barObject.GetComponent<Slider>();
        teleportProcessBar.fillRect = fillRect;
        teleportProcessBar.minValue = 0f;
        teleportProcessBar.maxValue = 1f;
        teleportProcessBar.value = 0f;
    }
}
