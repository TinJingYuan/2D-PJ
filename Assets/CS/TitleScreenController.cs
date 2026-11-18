using UnityEngine;
using UnityEngine.UI; // 確保使用 UI 命名空間
using System.Collections;

public class TitleScreenController : MonoBehaviour
{
    [Header("UI 元素")]
    [Tooltip("請拖入放在最前方的『微笑版』物件")]
    [SerializeField] private CanvasGroup smilingFaceGroup;

    [Header("動畫設定")]
    [SerializeField] private float fadeDuration = 0.6f;

    // 當觸發互動時（如點擊），讓頂層微笑消失，露出底層遮臉
    public void SwitchToMaskedFace()
    {
        StopAllCoroutines();
        StartCoroutine(FadeRoutine(0f)); // 0 代表完全透明（消失）
    }

    // 回到微笑狀態
    public void SwitchToSmilingFace()
    {
        StopAllCoroutines();
        StartCoroutine(FadeRoutine(1f)); // 1 代表不透明（顯示）
    }

    private IEnumerator FadeRoutine(float targetAlpha)
    {
        float startAlpha = smilingFaceGroup.alpha;
        float time = 0;
        while (time < fadeDuration)
        {
            time += Time.deltaTime;
            smilingFaceGroup.alpha = Mathf.Lerp(startAlpha, targetAlpha, time / fadeDuration);
            yield return null;
        }
        smilingFaceGroup.alpha = targetAlpha;
    }
}