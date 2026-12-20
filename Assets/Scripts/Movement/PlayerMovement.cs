
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using System.Collections.Generic;

public class PlayerMovement : MonoBehaviour
{
    [Header("Movement")]
    [SerializeField] private float speed = 1.5f;
    [SerializeField] private Rigidbody2D rb;
    [SerializeField] private Animator animator;
    [SerializeField] private Collider2D bodyCollider;

    [Header("Right Click Movement")]
    [SerializeField] private float stopDistance = 0.1f;

    private Vector2 moveInput;
    private Vector2 lastMoveDirection = Vector2.down;

    private Vector2 targetPosition;
    private bool isMovingToTarget = false;
    private float blockedTime = 0f;

    private Stat movementStat;
    private BladeAssasin bladeAssasin;

    private static readonly int MoveX =
        Animator.StringToHash("MoveX");

    private static readonly int MoveY =
        Animator.StringToHash("MoveY");

    private static readonly int MoveMagnitude =
        Animator.StringToHash("MoveMagnitude");

    private static readonly int LastMoveX =
        Animator.StringToHash("LastMoveX");

    private static readonly int LastMoveY =
        Animator.StringToHash("LastMoveY");

    private void Awake()
    {
        movementStat = GetComponent<Stat>();
        if (rb == null)
            rb = GetComponent<Rigidbody2D>();

        if (rb != null)
            rb.bodyType = RigidbodyType2D.Kinematic;

        if (bodyCollider != null &&
            (!bodyCollider.enabled || bodyCollider.isTrigger))
            bodyCollider = null;

        if (bodyCollider == null)
        {
            foreach (Collider2D col in GetComponents<Collider2D>())
            {
                if (col.enabled && !col.isTrigger)
                {
                    bodyCollider = col;
                    break;
                }
            }
        }

        // Tao collider chan neu chi co collider Trigger
        if (bodyCollider == null)
        {
            CapsuleCollider2D trigger =
                GetComponent<CapsuleCollider2D>();

            if (trigger != null)
            {
                CapsuleCollider2D solid =
                    gameObject.AddComponent<CapsuleCollider2D>();

                float footHeight = Mathf.Max(
                    0.08f,
                    Mathf.Min(trigger.size.y * 0.28f, 0.35f)
                );

                solid.direction = trigger.direction;
                solid.size = new Vector2(
                    Mathf.Max(0.08f, trigger.size.x * 0.65f),
                    footHeight
                );

                solid.offset = trigger.offset +
                    new Vector2(
                        0f,
                        (footHeight - trigger.size.y) * 0.5f
                    );

                solid.isTrigger = false;
                bodyCollider = solid;
            }
        }

        if (bodyCollider == null)
            Debug.LogError("Player thieu Body Collider!", this);

        if (animator == null)
            animator = GetComponent<Animator>();

        if (animator == null)
            animator = GetComponentInChildren<Animator>();

        bladeAssasin = GetComponent<BladeAssasin>();

        SetAnimationParameters(Vector2.zero, Vector2.down);
    }

    private void Update()
    {
        ReadInput();
        UpdateAnimation();
    }

    private void FixedUpdate()
    {
        if (HotkeysSettings.IsMenuOpen)
        {
            StopMoving();
            if (rb != null) rb.linearVelocity = Vector2.zero;
            return;
        }

        if (rb == null || bodyCollider == null)
            return;

        if (!bodyCollider.enabled || bodyCollider.isTrigger)
            return;

        if (bladeAssasin != null && bladeAssasin.IsDashing)
            return;

        rb.linearVelocity = Vector2.zero;

        Vector2 requested =
            moveInput * speed * (movementStat != null ? movementStat.AllStatsFactor : 1f) * Time.fixedDeltaTime;

        // Khong di qua diem dich
        if (isMovingToTarget)
        {
            float distance = Vector2.Distance(
                rb.position, targetPosition
            );

            if (distance <= stopDistance)
            {
                StopMoving();
                requested = Vector2.zero;
            }
            else
            {
                requested = Vector2.ClampMagnitude(
                    requested,
                    Mathf.Max(0f, distance - stopDistance)
                );
            }
        }

        // Kiem tra va cham
        Vector2 step = MovementCollision2D.AllowedStep(
            bodyCollider,
            requested
        );

        rb.MovePosition(rb.position + step);

        // Neu bi tuong chan thi dung
        if (isMovingToTarget &&
            requested.sqrMagnitude > 0.000001f)
        {
            if (step.sqrMagnitude < 0.000001f)
                blockedTime += Time.fixedDeltaTime;
            else
                blockedTime = 0f;

            if (blockedTime >= 0.4f)
                StopMoving();
        }
    }

    private void ReadInput()
    {
        // Cancel pending movement while changing settings, including an old click target.
        if (HotkeysSettings.IsMenuOpen)
        {
            StopMoving();
            return;
        }

        if (!HotkeysSettings.UseMouseMovement)
        {
            // WASD mode never reads a mouse movement command.
            StopMoving();
            moveInput = Vector2.ClampMagnitude(ReadWasdInput(), 1f);
            if (moveInput.sqrMagnitude > 0.001f)
                lastMoveDirection = moveInput.normalized;
            return;
        }

        // Mouse mode never reads WASD.
        // CHUOT PHAI: CHON VI TRI DEN
        if (Input.GetMouseButtonDown(1) &&
            !PointerOverInteractiveUI() &&
            Camera.main != null)
        {
            Vector3 mouseWorld =
                Camera.main.ScreenToWorldPoint(
                    Input.mousePosition
                );

            targetPosition = new Vector2(
                mouseWorld.x, mouseWorld.y
            );

            isMovingToTarget = true;
            blockedTime = 0f;
        }

        if (isMovingToTarget)
        {
            Vector2 position = rb != null
                ? rb.position
                : (Vector2)transform.position;

            Vector2 direction =
                targetPosition - position;

            if (direction.magnitude <= stopDistance)
            {
                StopMoving();
            }
            else
            {
                moveInput = direction.normalized;
            }
        }
        else
        {
            moveInput = Vector2.zero;
        }

        if (moveInput.sqrMagnitude > 0.001f)
            lastMoveDirection = moveInput.normalized;
    }

    public static Vector2 ReadWasdInput()
    {
        return new Vector2(
            (Input.GetKey(KeyCode.D) ? 1f : 0f) - (Input.GetKey(KeyCode.A) ? 1f : 0f),
            (Input.GetKey(KeyCode.W) ? 1f : 0f) - (Input.GetKey(KeyCode.S) ? 1f : 0f));
    }

    private void StopMoving()
    {
        isMovingToTarget = false;
        moveInput = Vector2.zero;
        blockedTime = 0f;
    }

    public void CancelClickMove()
    {
        StopMoving();
    }


    // Chi chan click tren nut UI tuong tac
    private bool PointerOverInteractiveUI()
    {
        if (EventSystem.current == null)
            return false;

        PointerEventData pointer =
            new PointerEventData(EventSystem.current);

        pointer.position = Input.mousePosition;

        List<RaycastResult> hits =
            new List<RaycastResult>();

        EventSystem.current.RaycastAll(pointer, hits);

        foreach (RaycastResult hit in hits)
        {
            if (hit.gameObject.GetComponentInParent<Selectable>() != null)
                return true;

            if (ExecuteEvents.GetEventHandler<IPointerClickHandler>(
                hit.gameObject) != null)
                return true;
        }

        return false;
    }

    private void UpdateAnimation()
    {
        if (animator == null)
            return;

        // Dang di: animation chay
        // Dung lai: animation dung yen
        SetAnimationParameters(
            moveInput,
            lastMoveDirection
        );
    }

    private void SetAnimationParameters(
        Vector2 movement,
        Vector2 facing)
    {
        if (animator == null)
            return;

        animator.SetFloat(MoveX, movement.x);
        animator.SetFloat(MoveY, movement.y);

        animator.SetFloat(
            MoveMagnitude,
            movement.magnitude
        );

        animator.SetFloat(LastMoveX, facing.x);
        animator.SetFloat(LastMoveY, facing.y);
    }
}
