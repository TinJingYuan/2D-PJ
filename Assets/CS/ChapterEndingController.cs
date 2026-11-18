using System.Collections;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;

public class ChapterEndingController : MonoBehaviour
{
    public enum InitialScreenState
    {
        Clear,  // 場景開始時正常顯示
        Black   // 場景開始時保持黑幕
    }
    [Header("場景切換")]
    [SerializeField] private string nextSceneName = "";

    [Header("切換場景後要送出的跨場景廣播")]
    [SerializeField] private string pendingBroadcastAfterLoad = "";
    [Header("開幕 / 閉幕 UI")]
    public CanvasGroup fadePanel;
    public CanvasGroup titleGroup;

    [Header("場景開始狀態")]
    public InitialScreenState initialScreenState = InitialScreenState.Clear;

    [Header("動畫時間")]
    public float fadeDuration = 2f;
    public float titleFadeDuration = 1f;
    public float titleStayDuration = 3f;
    public float blackPauseDuration = 0.8f;

    [Header("動畫完成後事件")]
    public UnityEvent onEndingFinished;
    public UnityEvent onOpeningFinished;
    private bool isPlaying = false;
    private bool revealingDoor, leavingDoor;
    internal bool IsDoorTransition => revealingDoor || leavingDoor;
    private const float DoorFadeDuration = .24f;

    internal void CoverDoorArrival()
    {
        if (fadePanel == null) return;
        fadePanel.alpha = 1f;
        fadePanel.blocksRaycasts = true;
    }

    internal void RevealDoorArrival()
    {
        if (fadePanel == null || isPlaying) return;
        CoverDoorArrival();
        revealingDoor = true;
        isPlaying = true;
        StartCoroutine(DoorFade(0, null));
    }

    internal void PlayDoorDeparture(System.Action load)
    {
        if (isPlaying || fadePanel == null) return;
        isPlaying = leavingDoor = true;
        StartCoroutine(DoorFade(1, load));
    }

    private IEnumerator DoorFade(float target, System.Action completed)
    {
        fadePanel.blocksRaycasts = true;
        if (revealingDoor) yield return null; // Scene Start initializes quest/UI while still opaque.
        yield return FadeCanvasGroup(fadePanel, fadePanel.alpha, target, DoorFadeDuration);
        bool arrived = revealingDoor;
        revealingDoor = false;
        isPlaying = false;
        fadePanel.blocksRaycasts = target > 0;
        if (arrived) onOpeningFinished?.Invoke();
        completed?.Invoke();
    }
    internal bool IsCoveringWorld => isActiveAndEnabled && (isPlaying ||
        (fadePanel != null && fadePanel.alpha > 0f && fadePanel.blocksRaycasts));

    private void Awake()
    {
        if (fadePanel == null || titleGroup == null)
        {
            Debug.LogError(
                "[ChapterEndingController] FadePanel 或 TitleGroup 尚未指定！",
                this
            );

            return;
        }

        titleGroup.alpha = 0f;

        // 第一關通常選 Clear
        // 第二天開幕場景選 Black
        if (initialScreenState == InitialScreenState.Black)
        {
            fadePanel.alpha = 1f;
            fadePanel.blocksRaycasts = true;
        }
        else
        {
            fadePanel.alpha = 0f;
            fadePanel.blocksRaycasts = false;
        }
    }

    // =========================================
    // 閉幕
    // 正常畫面 → 黑幕 → 標題 → 標題消失
    // =========================================
    public void PlayEnding() => PlayEnding(true);

    public void PlayEnding(bool showTitle)
    {
        if (isPlaying)
            return;

        StartCoroutine(EndingSequence(showTitle));
    }

    private IEnumerator EndingSequence(bool showTitle)
    {
        isPlaying = true;

        fadePanel.blocksRaycasts = true;
        titleGroup.alpha = 0f;
        // 1. 畫面慢慢變黑
        yield return FadeCanvasGroup(
            fadePanel,
            fadePanel.alpha,
            1f,
            fadeDuration
        );

        if (showTitle)
        {
            // 2. 黑畫面稍微停頓
            yield return WaitRealtime(blackPauseDuration);

            // 3. 閉幕標題淡入
            yield return FadeCanvasGroup(
                titleGroup,
                0f,
                1f,
                titleFadeDuration
            );

            // 4. 標題停留
            yield return WaitRealtime(titleStayDuration);

            // 5. 標題淡出
            yield return FadeCanvasGroup(
                titleGroup,
                1f,
                0f,
                titleFadeDuration
            );
        }

        // 保持黑畫面
        fadePanel.alpha = 1f;

        isPlaying = false;

        // 通知：「閉幕播放完成」
        onEndingFinished?.Invoke();

        // 如果有指定跨場景廣播，先記錄起來
        if (!string.IsNullOrWhiteSpace(pendingBroadcastAfterLoad))
        {
            GameBroadcast.SetPending(pendingBroadcastAfterLoad);
        }

        // 再切換場景
        if (!string.IsNullOrWhiteSpace(nextSceneName))
        {
            SceneManager.LoadScene(nextSceneName);
        }
    }

    // =========================================
    // 開幕
    // 黑幕 → 標題 → 標題消失 → 畫面亮起
    // =========================================
    public void PlayOpening()
    {
        if (isPlaying || revealingDoor)
            return;

        StartCoroutine(OpeningSequence());
    }

    private IEnumerator OpeningSequence()
    {
        isPlaying = true;

        // 開幕一定從黑畫面開始
        fadePanel.alpha = 1f;
        fadePanel.blocksRaycasts = true;
        titleGroup.alpha = 0f;

        // 1. 黑畫面停一下
        yield return WaitRealtime(blackPauseDuration);

        // 2. 開幕標題淡入
        yield return FadeCanvasGroup(
            titleGroup,
            0f,
            1f,
            titleFadeDuration
        );

        // 3. 標題停留
        yield return WaitRealtime(titleStayDuration);

        // 4. 標題淡出
        yield return FadeCanvasGroup(
            titleGroup,
            1f,
            0f,
            titleFadeDuration
        );

        // 5. 黑幕慢慢消失，露出場景
        yield return FadeCanvasGroup(
            fadePanel,
            1f,
            0f,
            fadeDuration
        );

        fadePanel.alpha = 0f;
        fadePanel.blocksRaycasts = false;

        isPlaying = false;

        // 通知：「開幕播放完成」
        onOpeningFinished?.Invoke();
    }

    // =========================================
    // CanvasGroup 淡入 / 淡出
    // =========================================
    private IEnumerator FadeCanvasGroup(
        CanvasGroup group,
        float from,
        float to,
        float duration)
    {
        if (duration <= 0f)
        {
            group.alpha = to;
            yield break;
        }

        float elapsed = 0f;
        group.alpha = from;

        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;

            float t = Mathf.Clamp01(elapsed / duration);

            group.alpha = Mathf.Lerp(
                from,
                to,
                t
            );

            yield return null;
        }

        group.alpha = to;
    }

    // 即使 Time.timeScale = 0 也可以正常等待
    private IEnumerator WaitRealtime(float duration)
    {
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            yield return null;
        }
    }

    [Header("純黑幕完成事件")]
    public UnityEvent onBlackoutFinished;

    // 只淡黑，不播放章節標題，也不立刻切換場景。
    public void PlayBlackoutOnly()
    {
        if (isPlaying)
            return;

        if (fadePanel == null)
        {
            Debug.LogError("[ChapterEndingController] 尚未指定 Fade Panel！", this);
            return;
        }

        isPlaying = true;
        StartCoroutine(BlackoutOnlySequence());
    }

    private IEnumerator BlackoutOnlySequence()
    {
        fadePanel.blocksRaycasts = true;

        if (titleGroup != null)
            titleGroup.alpha = 0f;

        yield return FadeCanvasGroup(
            fadePanel,
            fadePanel.alpha,
            1f,
            fadeDuration
        );

        yield return WaitRealtime(blackPauseDuration);

        isPlaying = false;

        // 全黑並停頓後，才通知圖片敘事開始。
        onBlackoutFinished?.Invoke();
    }

    // 圖片敘事全部結束後才呼叫。
    public void LoadNextScene()
    {
        if (string.IsNullOrWhiteSpace(nextSceneName))
        {
            Debug.LogWarning("[ChapterEndingController] 尚未指定 Next Scene Name！", this);
            return;
        }

        if (!string.IsNullOrWhiteSpace(pendingBroadcastAfterLoad))
            GameBroadcast.SetPending(pendingBroadcastAfterLoad);

        SceneManager.LoadScene(nextSceneName);
    }
}