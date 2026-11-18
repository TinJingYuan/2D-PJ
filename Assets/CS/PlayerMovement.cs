using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Rigidbody2D))]
[RequireComponent(typeof(Animator))]
[RequireComponent(typeof(SpriteRenderer))]
public class PlayerMovement : MonoBehaviour
{
    [Header("移動速度")]
    public float moveSpeed = 3.5f;

    private Rigidbody2D rb;
    private Animator animator;
    private SpriteRenderer sr;

    private Vector2 moveInput;

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        animator = GetComponent<Animator>();
        sr = GetComponent<SpriteRenderer>();
    }

    private ChapterEndingController[] transitions;

    private void Start() => transitions = FindObjectsByType<ChapterEndingController>();

    private bool MovementBlocked()
    {
        if (StoryInput.WorldBlocked) return true;
        // Chapter fades may intentionally cover visually active story/cutscene players.
        if (transitions == null) return false;
        foreach (var transition in transitions)
            if (transition != null && transition.IsDoorTransition) return true;
        return false;
    }

    internal void PlaceAt(Vector3 position, bool? faceLeft = null)
    {
        transform.position = position;
        rb.position = position;
        moveInput = Vector2.zero;
        rb.linearVelocity = Vector2.zero;
        if (faceLeft.HasValue) sr.flipX = faceLeft.Value;
        Physics2D.SyncTransforms();

        var camera = Camera.main;
        if (camera != null && camera.TryGetComponent<CameraFollow>(out var follow))
            follow.SnapToTarget();
    }

    void Update()
    {
        if (MovementBlocked())
        {
            moveInput = Vector2.zero;
            animator.SetBool("IsMoving", false);
            return;
        }

        // 讀取左右、上下輸入（A/D、W/S 或方向鍵）
        float moveX = 0f;
        float moveY = 0f;

        if (Keyboard.current != null)
        {
            if (Keyboard.current.wKey.isPressed || Keyboard.current.upArrowKey.isPressed) moveY += 1f;
            if (Keyboard.current.sKey.isPressed || Keyboard.current.downArrowKey.isPressed) moveY -= 1f;
            if (Keyboard.current.dKey.isPressed || Keyboard.current.rightArrowKey.isPressed) moveX += 1f;
            if (Keyboard.current.aKey.isPressed || Keyboard.current.leftArrowKey.isPressed) moveX -= 1f;
        }

        if (Gamepad.current != null)
        {
            Vector2 stick = Gamepad.current.leftStick.ReadValue();
            if (stick.sqrMagnitude > 0)
            {
                moveX = stick.x;
                moveY = stick.y;
            }
        }

        moveInput = new Vector2(moveX, moveY).normalized; // normalized 防止斜向移動速度變快

        // 是否正在移動
        bool isMoving = moveInput.sqrMagnitude > 0.01f;
        animator.SetBool("IsMoving", isMoving);

        // 角色左右翻面（依水平輸入判斷）
        if (moveInput.x > 0)
            sr.flipX = false; // 向右
        else if (moveInput.x < 0)
            sr.flipX = true;  // 向左
    }

    void FixedUpdate()
    {
        // 套用移動速度（含上下）
        rb.linearVelocity = MovementBlocked() ? Vector2.zero : moveInput * moveSpeed;
    }
}