using UnityEngine;

[RequireComponent(typeof(SpriteRenderer), typeof(Animator))]
public sealed class SoldierStandIdle : MonoBehaviour
{
    private static readonly int Motion = Animator.StringToHash("Motion");
    private const float MovementThresholdSquared = 0.00000001f;
    private const float StopGraceSeconds = 0.07f;

    private Animator animator;
    private SpriteRenderer visual;
    private Vector3 previousPosition;
    private float movingUntil;
    private bool facingLeft;

    public bool IsRunning { get; set; }

    private void OnEnable()
    {
        animator = GetComponent<Animator>();
        visual = GetComponent<SpriteRenderer>();
        previousPosition = transform.position;
        movingUntil = float.NegativeInfinity;
        facingLeft = false;
        animator.SetInteger(Motion, 0);
        visual.flipX = false;
    }

    private void LateUpdate()
    {
        Vector3 position = transform.position;
        Vector2 displacement = position - previousPosition;
        previousPosition = position;

        if (displacement.sqrMagnitude > MovementThresholdSquared)
        {
            movingUntil = Time.time + StopGraceSeconds;
            if (Mathf.Abs(displacement.x) > 0.0001f)
                facingLeft = displacement.x < 0f;
        }

        bool moving = Time.time < movingUntil;
        animator.SetInteger(Motion, moving ? (IsRunning ? 2 : 1) : 0);
        visual.flipX = moving && facingLeft;
    }
}
