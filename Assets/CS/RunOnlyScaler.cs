using UnityEngine;

public class RunOnlyScaler : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Transform visual;
    [SerializeField] private Animator animator;

    [Header("Detect Run State")]
    [SerializeField] private int layer = 0;
    [Tooltip("把「跑」狀態的 Tag 設為 Run")]
    [SerializeField] private string runStateTag = "Run";
    [Tooltip("如果你不想用 Tag，也可以用狀態名稱（例如：跑）當備援")]
    [SerializeField] private string runStateNameFallback = "跑";

    [Header("Scale")]
    [SerializeField] private float idleScale = 1f;
    [SerializeField] private float runScale = 1f;
    [SerializeField] private float smooth = 20f;

    private Vector3 baseScale;

    private void Awake()
    {
        if (visual == null) visual = transform;
        if (animator == null) animator = visual.GetComponent<Animator>() ?? GetComponent<Animator>();
        baseScale = visual.localScale;
    }

    // 用 LateUpdate：確保在 Animator 評估完當幀狀態後再套縮放，避免閃一下
    private void LateUpdate()
    {
        if (animator == null) return;

        bool inRun = IsRunState(animator.GetCurrentAnimatorStateInfo(layer));

        // 轉場中時，用「下一個狀態」當作當幀縮放依據
        if (animator.IsInTransition(layer))
        {
            var next = animator.GetNextAnimatorStateInfo(layer);
            inRun = IsRunState(next);
        }

        float targetMul = inRun ? runScale : idleScale;
        Vector3 target = baseScale * targetMul;

        if (smooth <= 0f) visual.localScale = target;
        else visual.localScale = Vector3.Lerp(visual.localScale, target, Time.deltaTime * smooth);
    }

    private bool IsRunState(AnimatorStateInfo info)
    {
        return info.IsTag(runStateTag) || info.IsName(runStateNameFallback);
    }
}
