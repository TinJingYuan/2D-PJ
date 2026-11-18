using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class DialogueTextController : MonoBehaviour
{
    [System.Serializable]
    public class DialogueLine
    {
        [Header("說話者名稱")]
        public string speakerName;

        [Header("說話者圖片")]
        public Sprite speakerPortrait;

        [Header("對話內容")]
        [TextArea(2, 5)]
        public string content;

        [Header("提示文字（可留空，自動判斷）")]
        public string breathingHint;
    }

    [Header("對話框根物件")]
    [SerializeField] private GameObject dialogueRoot;

    [Header("說話者圖片")]
    [SerializeField] private Image portraitImage;
    [SerializeField] private Image sceneIllustrationImage;
    [SerializeField] private Sprite sceneIllustration;
    private Vector2 illustrationTextAnchor;

    [Header("說話者名稱文字")]
    [SerializeField] private TextMeshProUGUI nameText;

    [Header("內容文字")]
    [SerializeField] private TextMeshProUGUI contentText;

    [Header("呼吸提示文字")]
    [SerializeField] private TextMeshProUGUI breathingText;

    [Header("是否在 Start 自動開始")]
    [SerializeField] private bool autoStartOnSceneLoad = false;

    [Header("開始後延遲幾秒顯示（只影響自動開始）")]
    [SerializeField] private float showDelay = 0f;

    [Header("對話內容列表")]
    [SerializeField] private DialogueLine[] dialogueLines;

    [Header("呼吸效果設定")]
    [SerializeField] private bool useBreathingEffect = true;
    [SerializeField] private float breathingSpeed = 2f;
    [SerializeField][Range(0f, 1f)] private float minAlpha = 0.3f;
    [SerializeField][Range(0f, 1f)] private float maxAlpha = 1f;

    [Header("最後一句結束後自動送出廣播（可留空）")]
    [SerializeField] private string onDialogueFinishedBroadcast = "";

    [Header("一次性對話設定")]
    [SerializeField] private bool playOnlyOnce = false;

    [Tooltip("同一段對話請給唯一ID，例如 HOME_FATHER_DAY1。留空時會自動用場景名稱+物件名稱。")]
    [SerializeField] private string dialogueUniqueID = "";

    [Tooltip("勾選後，關閉遊戲再開也會記得這段對話已播放。")]
    [SerializeField] private bool savePlayedStateToPlayerPrefs = false;

    [System.Serializable]
    public class ReplyOption
    {
        public string answer;
        [TextArea] public string response;
    }

    [SerializeField] private int choiceAfterLine = -1;
    [SerializeField] private string choicePrompt;
    [SerializeField] private ReplyOption[] replyOptions;
    [SerializeField] private DialogueChoicePanel choicePanel;
    private bool replied;
    public bool IsChoosing { get; private set; }

    private static DialogueTextController visibleDialogue;
    internal static bool IsVisible => visibleDialogue != null && visibleDialogue.isDialogueVisible &&
        visibleDialogue.dialogueRoot != null && visibleDialogue.dialogueRoot.activeInHierarchy;

    private bool isDialogueVisible = false;
    private int shownFrame = -1;
    private bool hasStarted = false;
    private int currentLineIndex = 0;

    private void Awake()
    {
        if (sceneIllustrationImage != null && contentText != null) illustrationTextAnchor = contentText.rectTransform.anchorMin;
        ForceHideDialogue();
    }

    private void Start()
    {
        if (ShouldSkipBecauseAlreadyPlayed()) return;

        if (autoStartOnSceneLoad)
        {
            StartCoroutine(BeginDialogueAfterDelay());
        }
    }

    private void Update()
    {
        if (!hasStarted || IllustratedStoryPlayer.HasActiveStory)
            return;

        if (isDialogueVisible && visibleDialogue == this && Time.frameCount > shownFrame)
        {
            if (IsChoosing)
            {
                if (StoryInput.TryChoose(replyOptions.Length, out int selected))
                    choicePanel.Select(selected);
            }
            else if (StoryInput.TryAdvance())
            {
                HandleNextStep();
                return;
            }
        }

        if (!isDialogueVisible || !useBreathingEffect || breathingText == null)
            return;

        UpdateBreathingEffect();
    }

    private IEnumerator BeginDialogueAfterDelay()
    {
        if (showDelay > 0f)
            yield return new WaitForSeconds(showDelay);

        BeginDialogueInternal();
    }

    private void BeginDialogueInternal()
    {
        if (IsVisible || IllustratedStoryPlayer.HasActiveStory || ShouldSkipBecauseAlreadyPlayed()) return;
        if (dialogueLines == null || dialogueLines.Length == 0)
        {
            Debug.LogWarning("[DialogueTextController] 沒有設定任何對話內容。");
            return;
        }

        hasStarted = true;
        replied = false;
        currentLineIndex = 0;
        ShowCurrentLine();
    }

    private void HandleNextStep()
    {
        if (dialogueLines == null || dialogueLines.Length == 0)
        {
            MarkDialogueAsPlayed();
            HideDialogue();
            return;
        }

        if (!replied && currentLineIndex == choiceAfterLine && replyOptions?.Length is 2 or 3)
        {
            var line = dialogueLines[currentLineIndex];
            PresentChoices(line.speakerName, line.speakerPortrait, choicePrompt, replyOptions, selected =>
            {
                replied = true;
                ShowDialogue(line.speakerName, line.speakerPortrait, replyOptions[selected].response, StoryInput.ContinueHint);
            });
            return;
        }

        if (currentLineIndex < dialogueLines.Length - 1)
        {
            currentLineIndex++;
            ShowCurrentLine();
        }
        else
        {
            MarkDialogueAsPlayed();
            HideDialogue();

            if (!string.IsNullOrWhiteSpace(onDialogueFinishedBroadcast))
            {
                GameBroadcast.Send(onDialogueFinishedBroadcast);
            }
        }
    }

    private void ShowCurrentLine()
    {
        if (dialogueLines == null || dialogueLines.Length == 0)
            return;

        DialogueLine line = dialogueLines[currentLineIndex];

        ShowDialogue(
            line.speakerName,
            line.speakerPortrait,
            line.content,
            line.breathingHint
        );
    }

    private bool PresentChoices(string speakerName, Sprite portrait, string question, ReplyOption[] options, System.Action<int> select)
    {
        if (choicePanel == null)
        {
            Debug.LogError("[DialogueTextController] 缺少對話選項面板。", this);
            return false;
        }

        ShowDialogue(speakerName, portrait, question, "點選回答");
        IsChoosing = true;
        choicePanel.Open(options, selected =>
        {
            StoryInput.BlockWorldForFrame();
            select(selected);
        });
        return true;
    }

    public IEnumerator SelectReply(string speakerName, Sprite portrait, string question, ReplyOption[] options, System.Action<int> done)
    {
        if (options?.Length is not (2 or 3)) yield break;
        int selected = -1;
        if (!PresentChoices(speakerName, portrait, question, options, index => selected = index))
            yield break;

        while (selected < 0 && IsChoosing && visibleDialogue == this && choicePanel.isActiveAndEnabled)
        {
            yield return null;
            if (selected < 0 && StoryInput.TryChoose(options.Length, out int index))
                choicePanel.Select(index);
        }

        if (selected >= 0)
        {
            IsChoosing = false;
            done(selected);
        }
    }

    public IEnumerator ChooseReply(string speakerName, Sprite portrait, string question, ReplyOption[] options)
    {
        if (options?.Length is not (2 or 3)) yield break;
        int selected = -1;
        yield return SelectReply(speakerName, portrait, question, options, index => selected = index);
        if (selected < 0) yield break;
        ShowDialogue(speakerName, portrait, options[selected].response, StoryInput.ContinueHint);
        yield return StoryInput.WaitForAdvance();
        HideDialogue();
    }

    public void ShowDialogue(string speakerName, Sprite speakerPortrait, string content, string breathingHint)
    {
        IsChoosing = false;
        choicePanel?.Close();
        if (dialogueRoot != null)
            dialogueRoot.SetActive(true);

        ShowSceneIllustration(true);

        if (nameText != null)
        {
            nameText.text = speakerName;
            SetTextAlpha(nameText, 1f);
            nameText.gameObject.SetActive(!string.IsNullOrWhiteSpace(speakerName));
        }

        if (portraitImage != null)
        {
            portraitImage.sprite = speakerPortrait;
            portraitImage.preserveAspect = true;
            portraitImage.gameObject.SetActive(speakerPortrait != null);

            Color portraitColor = portraitImage.color;
            portraitColor.a = 1f;
            portraitImage.color = portraitColor;
        }

        if (contentText != null)
        {
            contentText.text = content;
            SetTextAlpha(contentText, 1f);
        }

        if (breathingText != null)
        {
            bool isLastLine = dialogueLines == null || currentLineIndex >= dialogueLines.Length - 1;

            if (string.IsNullOrWhiteSpace(breathingHint))
            {
                breathingHint = isLastLine ? "Space 關閉" : StoryInput.ContinueHint;
            }

            breathingText.text = breathingHint.Contains("空白鍵") ? StoryInput.ContinueHint : breathingHint;
            breathingText.gameObject.SetActive(true);
            SetTextAlpha(breathingText, maxAlpha);
        }

        isDialogueVisible = true;
        shownFrame = Time.frameCount;
        visibleDialogue = this;
        StoryInput.BlockWorldForFrame();
    }

    private void ShowSceneIllustration(bool visible)
    {
        if (sceneIllustrationImage == null) return;

        sceneIllustrationImage.sprite = visible ? sceneIllustration : null;
        sceneIllustrationImage.gameObject.SetActive(visible && sceneIllustration != null);
        if (contentText == null) return;
        var anchor = illustrationTextAnchor;
        if (visible && portraitImage != null)
            anchor.x = Mathf.Max(anchor.x, portraitImage.rectTransform.anchorMax.x);
        contentText.rectTransform.anchorMin = anchor;
    }

    public IEnumerator InspectDocument(CanvasGroup group, Image image, Sprite document,
        DialogueLine[] pages, System.Action confirm)
    {
        if (image != null) image.sprite = document;
        if (group != null) group.alpha = document != null ? 1f : 0f;

        foreach (var page in pages)
        {
            ShowDialogue(page.speakerName, page.speakerPortrait, page.content, "Space 繼續　Esc 返回");
            yield return null;
            while (true)
            {
                if (StoryInput.TryCancel())
                {
                    if (group != null) group.alpha = 0;
                    HideDialogue();
                    yield break;
                }
                if (StoryInput.TryAdvance()) break;
                yield return null;
            }
        }

        if (group != null) group.alpha = 0;
        HideDialogue();
        confirm?.Invoke();
    }

    public void HideDialogue()
    {
        IsChoosing = false;
        choicePanel?.Close();
        isDialogueVisible = false;
        hasStarted = false;
        if (visibleDialogue == this)
        {
            visibleDialogue = null;
            StoryInput.BlockWorldForFrame();
        }
        ShowSceneIllustration(false);

        if (portraitImage != null)
        {
            portraitImage.sprite = null;
            portraitImage.gameObject.SetActive(false);
        }

        if (dialogueRoot != null)
            dialogueRoot.SetActive(false);
    }

    private void ForceHideDialogue()
    {
        ShowSceneIllustration(false);
        isDialogueVisible = false;
        hasStarted = false;
        currentLineIndex = 0;

        if (dialogueRoot != null)
            dialogueRoot.SetActive(false);

        if (nameText != null)
        {
            nameText.text = "";
            SetTextAlpha(nameText, 1f);
            nameText.gameObject.SetActive(false);
        }

        if (contentText != null)
        {
            contentText.text = "";
            SetTextAlpha(contentText, 1f);
        }

        if (breathingText != null)
        {
            breathingText.text = "";
            SetTextAlpha(breathingText, maxAlpha);
            breathingText.gameObject.SetActive(false);
        }

        if (portraitImage != null)
        {
            portraitImage.sprite = null;
            portraitImage.gameObject.SetActive(false);
        }
    }

    private void UpdateBreathingEffect()
    {
        float t = Mathf.PingPong(Time.time * breathingSpeed, 1f);
        float alpha = Mathf.Lerp(minAlpha, maxAlpha, t);
        SetTextAlpha(breathingText, alpha);
    }

    private void SetTextAlpha(TextMeshProUGUI target, float alpha)
    {
        if (target == null)
            return;

        Color color = target.color;
        color.a = alpha;
        target.color = color;
    }

    public bool HasPlayed => ShouldSkipBecauseAlreadyPlayed();

    private bool ShouldSkipBecauseAlreadyPlayed()
    {
        if (!playOnlyOnce)
            return false;

        string key = GetDialogueFlagKey();

        if (GameFlag.Has(key))
            return true;

        if (savePlayedStateToPlayerPrefs && StoryProgress.GetInt(key) == 1)
        {
            GameFlag.Set(key);
            return true;
        }

        return false;
    }

    private string GetDialogueFlagKey()
    {
        if (!string.IsNullOrWhiteSpace(dialogueUniqueID))
            return "DIALOGUE_PLAYED_" + dialogueUniqueID.Trim();

        string sceneName = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;
        return "DIALOGUE_PLAYED_" + sceneName + "_" + gameObject.name;
    }

    private void MarkDialogueAsPlayed()
    {
        if (!playOnlyOnce)
            return;

        string key = GetDialogueFlagKey();
        GameFlag.Set(key);

        if (savePlayedStateToPlayerPrefs)
        {
            StoryProgress.SetInt(key, 1);
            StoryProgress.Save();
        }
    }

    /// <summary>
    /// 給 BroadcastResponder / UnityEvent 呼叫：收到廣播後立即開始對話。
    /// </summary>
    public void BeginDialogueFromBroadcast()
    {
        if (IsVisible) return;
        StopAllCoroutines();
        BeginDialogueInternal();
    }

    /// <summary>
    /// 測試用：清除這段對話已播放紀錄。
    /// </summary>
    public void ResetPlayedState()
    {
        string key = GetDialogueFlagKey();
        GameFlag.Remove(key);
        if (savePlayedStateToPlayerPrefs)
        {
            StoryProgress.Remove(key);
            StoryProgress.Save();
        }
    }

    /// <summary>
    /// 外部可手動結束對話並送出廣播。
    /// </summary>
    public void EndDialogueAndBroadcast(string eventName)
    {
        MarkDialogueAsPlayed();
        HideDialogue();

        if (!string.IsNullOrWhiteSpace(eventName))
        {
            GameBroadcast.Send(eventName);
        }
    }
}
