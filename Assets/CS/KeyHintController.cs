using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;

public class KeyHintController : MonoBehaviour
{
    [Serializable]
    public class KeyHint
    {
        [Header("對應按鍵")]
        public KeyCode key;

        [Header("這個按鍵對應的物件")]
        public GameObject hintObject;

        [HideInInspector] public bool pressed;
        [HideInInspector] public bool fadeComplete;
        [HideInInspector] public bool isFading;
    }

    [Header("整組 WASD 根物件")]
    [SerializeField] private GameObject tutorialRoot;

    [Header("按鍵提示列表")]
    [SerializeField] private List<KeyHint> keyHints = new List<KeyHint>();

    [Header("整組淡入秒數")]
    [SerializeField] private float groupFadeInDuration = 0.6f;

    [Header("每顆按鍵淡出秒數")]
    [SerializeField] private float keyFadeOutDuration = 1.0f;

    [Header("淡入完成後再延遲幾秒開始偵測輸入")]
    [SerializeField] private float inputEnableDelay = 0.15f;

    [Header("全部完成後是否隱藏整組")]
    [SerializeField] private bool hideRootWhenFinished = true;

    [Header("全部完成後延遲隱藏秒數")]
    [SerializeField] private float hideRootDelay = 0.15f;

    [Header("完成後送出的廣播名稱")]
    [SerializeField] private string onCompleteBroadcastName = "MOVE_DONE";

    private bool inputEnabled = false;
    private bool allFinished = false;

    private void Awake()
    {
        if (tutorialRoot == null)
            tutorialRoot = gameObject;

        ResetAllHints();
        SetObjectAlphaRecursive(tutorialRoot, 0f);
        tutorialRoot.SetActive(true);
    }

    private void Start()
    {
        StartCoroutine(FadeInGroupRoutine());
        StartCoroutine(EnableInputAfterDelay());
    }

    private void Update()
    {
        if (!inputEnabled || allFinished)
            return;

        HandleInput();
    }

    private void ResetAllHints()
    {
        foreach (var hint in keyHints)
        {
            if (hint == null || hint.hintObject == null)
                continue;

            hint.pressed = false;
            hint.fadeComplete = false;
            hint.isFading = false;

            hint.hintObject.SetActive(true);
            SetObjectAlphaRecursive(hint.hintObject, 1f);
        }
    }

    private IEnumerator FadeInGroupRoutine()
    {
        float timer = 0f;

        while (timer < groupFadeInDuration)
        {
            timer += Time.deltaTime;
            float t = Mathf.Clamp01(timer / groupFadeInDuration);
            t = Mathf.SmoothStep(0f, 1f, t);

            SetObjectAlphaRecursive(tutorialRoot, t);
            yield return null;
        }

        SetObjectAlphaRecursive(tutorialRoot, 1f);
    }

    private IEnumerator EnableInputAfterDelay()
    {
        yield return new WaitForSeconds(groupFadeInDuration + inputEnableDelay);
        inputEnabled = true;
    }

    private bool IsKeyDown(KeyCode keycode)
    {
        if (Keyboard.current == null) return false;

        switch (keycode)
        {
            case KeyCode.W: return Keyboard.current.wKey.wasPressedThisFrame;
            case KeyCode.A: return Keyboard.current.aKey.wasPressedThisFrame;
            case KeyCode.S: return Keyboard.current.sKey.wasPressedThisFrame;
            case KeyCode.D: return Keyboard.current.dKey.wasPressedThisFrame;
            case KeyCode.E: return Keyboard.current.eKey.wasPressedThisFrame;
            case KeyCode.F: return Keyboard.current.fKey.wasPressedThisFrame;
            case KeyCode.Q: return Keyboard.current.qKey.wasPressedThisFrame;
            case KeyCode.R: return Keyboard.current.rKey.wasPressedThisFrame;
            case KeyCode.Space: return Keyboard.current.spaceKey.wasPressedThisFrame;
            case KeyCode.Return: return Keyboard.current.enterKey.wasPressedThisFrame;
            case KeyCode.Escape: return Keyboard.current.escapeKey.wasPressedThisFrame;
            case KeyCode.UpArrow: return Keyboard.current.upArrowKey.wasPressedThisFrame;
            case KeyCode.DownArrow: return Keyboard.current.downArrowKey.wasPressedThisFrame;
            case KeyCode.LeftArrow: return Keyboard.current.leftArrowKey.wasPressedThisFrame;
            case KeyCode.RightArrow: return Keyboard.current.rightArrowKey.wasPressedThisFrame;
            default: return false;
        }
    }

    private void HandleInput()
    {
        foreach (var hint in keyHints)
        {
            if (hint == null || hint.hintObject == null)
                continue;

            if (!hint.pressed && !hint.isFading && IsKeyDown(hint.key))
            {
                Debug.Log($"觸發：{hint.key} / 物件：{hint.hintObject.name}");
                hint.pressed = true;
                hint.isFading = true;
                StartCoroutine(FadeOutKeyRoutine(hint));
            }
        }
    }

    private IEnumerator FadeOutKeyRoutine(KeyHint hint)
    {
        float timer = 0f;

        while (timer < keyFadeOutDuration)
        {
            timer += Time.deltaTime;
            float t = Mathf.Clamp01(timer / keyFadeOutDuration);
            t = Mathf.SmoothStep(0f, 1f, t);

            float alpha = Mathf.Lerp(1f, 0f, t);
            SetObjectAlphaRecursive(hint.hintObject, alpha);

            yield return null;
        }

        SetObjectAlphaRecursive(hint.hintObject, 0f);
        hint.hintObject.SetActive(false);
        hint.isFading = false;
        hint.fadeComplete = true;

        CheckAllFinished();
    }

    private void CheckAllFinished()
    {
        foreach (var hint in keyHints)
        {
            if (hint == null || hint.hintObject == null)
                continue;

            if (!hint.fadeComplete)
                return;
        }

        allFinished = true;
        StartCoroutine(FinishRoutine());
    }

    private IEnumerator FinishRoutine()
    {
        if (hideRootWhenFinished)
        {
            yield return new WaitForSeconds(hideRootDelay);

            if (tutorialRoot != null)
                tutorialRoot.SetActive(false);
        }

        if (!string.IsNullOrWhiteSpace(onCompleteBroadcastName))
        {
            GameBroadcast.Send(onCompleteBroadcastName);
        }
    }

    /// <summary>
    /// 同時支援 UI(Graphic) 和 SpriteRenderer 的透明度
    /// </summary>
    private void SetObjectAlphaRecursive(GameObject root, float alpha)
    {
        if (root == null)
            return;

        // UI
        Graphic[] graphics = root.GetComponentsInChildren<Graphic>(true);
        foreach (var g in graphics)
        {
            Color c = g.color;
            c.a = alpha;
            g.color = c;
        }

        // Sprite
        SpriteRenderer[] renderers = root.GetComponentsInChildren<SpriteRenderer>(true);
        foreach (var sr in renderers)
        {
            Color c = sr.color;
            c.a = alpha;
            sr.color = c;
        }
    }

    /// <summary>
    /// 外部可手動重播整組教學
    /// </summary>
    public void RestartHints()
    {
        StopAllCoroutines();

        inputEnabled = false;
        allFinished = false;

        ResetAllHints();
        SetObjectAlphaRecursive(tutorialRoot, 0f);
        tutorialRoot.SetActive(true);

        StartCoroutine(FadeInGroupRoutine());
        StartCoroutine(EnableInputAfterDelay());
    }
}

/// <summary>
/// 全域廣播系統：像 Scratch 的「發送廣播」
/// 任何腳本都可以直接呼叫 GameBroadcast.Send("事件名");
/// </summary>
public static class GameBroadcast
{
    public static event Action<string> OnBroadcast;

    private static string pendingBroadcast = "";
    internal static string Pending => pendingBroadcast;

    public static void Send(string eventName)
    {
        if (string.IsNullOrWhiteSpace(eventName))
            return;

        Debug.Log($"[GameBroadcast] Send => {eventName}");
        OnBroadcast?.Invoke(eventName);
    }

    /// <summary>
    /// 跨場景暫存廣播：切場景前先 SetPending，新場景的 BroadcastResponder 會 SendPending。
    /// </summary>
    public static void SetPending(string eventName)
    {
        if (string.IsNullOrWhiteSpace(eventName))
            return;

        pendingBroadcast = eventName;
        Debug.Log($"[GameBroadcast] Pending Set => {eventName}");
    }

    public static void SendPending()
    {
        if (string.IsNullOrWhiteSpace(pendingBroadcast))
            return;

        string eventName = pendingBroadcast;
        pendingBroadcast = "";
        SceneDoorTrigger.ResolvePendingArrival();
        Send(eventName);
    }

    public static void ClearPending()
    {
        pendingBroadcast = "";
    }
}

// Story flags keep their original names and share the Quest progress store.
public static class GameFlag
{
    public static bool Has(string key) => !string.IsNullOrWhiteSpace(key) &&
        StoryProgress.GetInt("FLAG_" + key) == 1;

    public static void Set(string key)
    {
        if (string.IsNullOrWhiteSpace(key)) return;
        StoryProgress.SetInt("FLAG_" + key, 1);
        StoryProgress.Save();
        Debug.Log("[GameFlag] Set => " + key);
    }

    public static void Remove(string key)
    {
        if (string.IsNullOrWhiteSpace(key)) return;
        StoryProgress.Remove("FLAG_" + key);
        StoryProgress.Save();
    }
}
