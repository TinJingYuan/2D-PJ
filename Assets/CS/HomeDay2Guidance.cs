using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class HomeDay2Guidance : MonoBehaviour
{
    public ChapterEndingController opening;
    public DialogueTextController dialogue;
    public SceneDoorTrigger door;
    public TMP_FontAsset font;
    public string completedEvent = "HOME_DAY2_GUIDANCE_DONE";
    public string seenFlag = "HOME_DAY2_GUIDANCE_SEEN";
    [TextArea] public string objective = "到屋外查看\n前往左側出口，靠近後按 F 出門。";
    private PlayerMovement player;
    private Rigidbody2D body;
    private bool movementWasEnabled, doorWasEnabled, started, speaking, ready;
    private GameObject guideUI;
    private TMP_Text doorLabel;
    private void Awake()
    {
        player = FindAnyObjectByType<PlayerMovement>();
        if (player != null)
        {
            movementWasEnabled = player.enabled;
            body = player.GetComponent<Rigidbody2D>();
            player.enabled = false;
            if (body != null) body.linearVelocity = Vector2.zero;
            var animator = player.GetComponent<Animator>();
            if (animator != null) animator.SetBool("IsMoving", false);
        }
        if (door != null) { doorWasEnabled = door.enabled; door.enabled = false; }
        CreateGuide();
    }
    private void OnEnable()
    {
        GameBroadcast.OnBroadcast += Receive;
        if (opening != null) opening.onOpeningFinished.AddListener(ShowDialogue);
    }
    private IEnumerator Start() { yield return null; BeginOpening(); }
    public void BeginOpening()
    {
        if (started) return;
        started = true;
        if (GameFlag.Has(seenFlag))
        {
            if (opening != null && opening.fadePanel != null && !opening.IsDoorTransition)
            { opening.fadePanel.alpha = 0; opening.fadePanel.blocksRaycasts = false; }
            Unlock();
        }
        else if (opening != null) opening.PlayOpening();
        else ShowDialogue();
    }
    private void ShowDialogue()
    {
        if (ready || speaking) return;
        speaking = true;
        if (dialogue != null) dialogue.BeginDialogueFromBroadcast();
        else Unlock();
    }
    private void Receive(string message)
    {
        if (message != completedEvent || !speaking || ready) return;
        GameFlag.Set(seenFlag);
        Unlock();
    }
    private void Unlock()
    {
        ready = true;
        if (player != null) player.enabled = movementWasEnabled;
        if (door != null) door.enabled = doorWasEnabled;
        if (guideUI != null) guideUI.SetActive(true);
    }
    private void LateUpdate()
    {
        if (!ready || doorLabel == null || door == null || Camera.main == null) return;
        doorLabel.transform.position = Camera.main.WorldToScreenPoint(door.transform.position + Vector3.up * 1.25f);
    }
    private void CreateGuide()
    {
        guideUI = new GameObject("Day2ObjectiveUI", typeof(Canvas), typeof(CanvasScaler));
        var canvas = guideUI.GetComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.sortingOrder = 80;
        var scaler = guideUI.GetComponent<CanvasScaler>(); scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920,1080); scaler.matchWidthOrHeight = .5f;
        var panel = new GameObject("Objective", typeof(RectTransform), typeof(Image));
        panel.transform.SetParent(guideUI.transform,false);
        var rect = panel.GetComponent<RectTransform>();rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0,1);
        rect.anchoredPosition = new Vector2(28,-28);rect.sizeDelta = new Vector2(760,120);
        var image = panel.GetComponent<Image>();image.color = new Color(0,0,0,.7f);image.raycastTarget = false;
        var text = MakeText("ObjectiveText",panel.transform,30);text.text = objective;text.alignment = TextAlignmentOptions.MidlineLeft;
        text.rectTransform.anchorMin = Vector2.zero;text.rectTransform.anchorMax = Vector2.one;
        text.rectTransform.offsetMin = new Vector2(20,10);text.rectTransform.offsetMax = new Vector2(-20,-10);
        doorLabel = MakeText("ExitLabel",guideUI.transform,28);doorLabel.text = "出口\n靠近按 F";
        doorLabel.alignment = TextAlignmentOptions.Center;doorLabel.rectTransform.sizeDelta = new Vector2(250,95);
        guideUI.SetActive(false);
    }
    private TMP_Text MakeText(string name,Transform parent,float size)
    {
        var go = new GameObject(name,typeof(RectTransform),typeof(TextMeshProUGUI));go.transform.SetParent(parent,false);
        var text = go.GetComponent<TextMeshProUGUI>();text.font = font;text.fontSize = size;text.color = Color.white;text.raycastTarget = false;return text;
    }
    private void OnDisable()
    {
        GameBroadcast.OnBroadcast -= Receive;
        if (opening != null) opening.onOpeningFinished.RemoveListener(ShowDialogue);
        if (player != null) player.enabled = movementWasEnabled;
        if (door != null) door.enabled = doorWasEnabled;
    }
    private void OnDestroy() { if (guideUI != null) Destroy(guideUI); }
}
