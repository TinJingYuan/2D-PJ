using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class NewHomeEveningController : MonoBehaviour
{
    public NewHomeQuestController quest;
    public NewHomeSceneController sceneController;
    public ChapterEndingController transition;
    public Transform residence;
    public NewHomeInteractionPoint motherPoint, fatherPoint;
    public DialogueTextController motherEvening, fatherEvening;
    public Vector3 motherOffset = new Vector3(-1.5f, -0.6f, 0);
    public Vector3 fatherOffset = new Vector3(1.5f, -0.6f, 0);
    public RectTransform uiParent;
    public TMP_FontAsset font;
    public GameObject gameplayUI;
    [TextArea] public string restQuestion = "要進入住處休息，結束今天嗎？";
    [TextArea] public string nightText = "夜色籠罩了陌生的地方。\n我們靠著家人，在簡陋的住處裡睡下。";
    public string nextMorningScene = "New Home Morning";
    public string dayEndedBroadcast = "NEW_HOME_DAY_ENDED";
    [Header("已保存的休息 UI")]
    public GameObject savedPanel;
    public TMP_Text savedHeading, savedBody, savedHint;
    public Button savedRestButton, savedCancelButton;
    public Color choiceSelected = new Color(.42f,.32f,.17f,1);
    public Color choiceNormal = new Color(.18f,.18f,.18f,1);
    private enum Phase { Exploring, Choosing, Fading, Ended }
    private Phase phase;
    private GameObject panel;
    private TMP_Text heading, body, hint;
    private Button restButton, cancelButton;
    private int openedFrame;
    private bool chooseRest, prepared;
    public bool CanRest => phase == Phase.Exploring && quest != null && quest.CanRest;

    private void Awake() { BuildUI(); }
    private void OnEnable()
    {
        GameBroadcast.OnBroadcast += Receive;
        if (transition != null) transition.onBlackoutFinished.AddListener(FinishDay);
    }
    private void Start() { if (quest != null && quest.HomeBuilt) PrepareEvening(); }
    private void OnDisable()
    {
        GameBroadcast.OnBroadcast -= Receive;
        if (transition != null) transition.onBlackoutFinished.RemoveListener(FinishDay);
    }
    private void OnDestroy() { if (panel != null && savedPanel == null) Destroy(panel); }
    private void Receive(string message)
    {
        if (message == "NEW_HOME_BUILT" && quest != null && quest.HomeBuilt) PrepareEvening();
    }
    private void PrepareEvening()
    {
        if (prepared || residence == null) return;
        prepared = true;
        if (motherPoint != null)
        {
            motherPoint.transform.position = residence.position + motherOffset;
            motherPoint.dialogue = motherEvening;
        }
        if (fatherPoint != null)
        {
            fatherPoint.transform.position = residence.position + fatherOffset;
            fatherPoint.dialogue = fatherEvening;
        }
    }
    public void OpenRestChoice()
    {
        if (!CanRest || panel == null || sceneController == null || transition == null || transition.fadePanel == null) return;
        sceneController.BeginCutscene();
        phase = Phase.Choosing;
        if (UnityEngine.EventSystems.EventSystem.current != null)
            UnityEngine.EventSystems.EventSystem.current.SetSelectedGameObject(null);
        openedFrame = Time.frameCount;
        chooseRest = false;
        heading.text = "休息";
        body.text = restQuestion;
        hint.text = "1 休息　2 取消　Esc 返回";
        restButton.gameObject.SetActive(true);
        cancelButton.gameObject.SetActive(true);
        panel.SetActive(true);
        UpdateChoice();
    }
    private void Update()
    {
        if (phase == Phase.Ended && Time.frameCount != openedFrame && StoryInput.TryAdvance())
        {
            if (Application.CanStreamedLevelBeLoaded(nextMorningScene))
                UnityEngine.SceneManagement.SceneManager.LoadScene(nextMorningScene);
            else Debug.LogError("找不到隔天場景：" + nextMorningScene, this);
            return;
        }
        if (phase != Phase.Choosing || Time.frameCount == openedFrame || Keyboard.current == null) return;
        var keys = Keyboard.current;
        if (StoryInput.TryCancel()) { CancelRest(); return; }
        if (StoryInput.TryChoose(2, out int selected))
        {
            if (selected == 0) ConfirmRest(); else CancelRest();
            return;
        }
        if (keys.leftArrowKey.wasPressedThisFrame || keys.rightArrowKey.wasPressedThisFrame)
        { chooseRest = !chooseRest; UpdateChoice(); }
        if (keys.enterKey.wasPressedThisFrame)
        { if (chooseRest) ConfirmRest(); else CancelRest(); }
    }
    private void UpdateChoice()
    {
        restButton.image.color = chooseRest ? choiceSelected : choiceNormal;
        cancelButton.image.color = !chooseRest ? choiceSelected : choiceNormal;
    }
    public void CancelRest()
    {
        if (phase != Phase.Choosing) return;
        panel.SetActive(false);
        phase = Phase.Exploring;
        sceneController.FinishOpening();
    }
    public void ConfirmRest()
    {
        if (phase != Phase.Choosing || !quest.CanRest) return;
        phase = Phase.Fading;
        panel.SetActive(false);
        if (gameplayUI != null) gameplayUI.SetActive(false);
        transition.PlayBlackoutOnly();
    }
    public void RestoreDayEnd()
    {
        sceneController.BeginCutscene();
        if (gameplayUI != null) gameplayUI.SetActive(false);
        phase = Phase.Fading;
        FinishDay();
    }
    private void FinishDay()
    {
        if (phase != Phase.Fading) return;
        phase = Phase.Ended;
        quest.MarkDayEnded();
        heading.text = "本日結束";
        body.text = nightText;
        hint.text = "Space 進入隔天";
        openedFrame = Time.frameCount;
        restButton.gameObject.SetActive(false);
        cancelButton.gameObject.SetActive(false);
        panel.SetActive(true);
        // Keep the night card until the player chooses to continue to morning.
        if (!string.IsNullOrWhiteSpace(dayEndedBroadcast)) GameBroadcast.Send(dayEndedBroadcast);
    }
    private void BuildUI()
    {
        if(savedPanel!=null){
            panel=savedPanel;heading=savedHeading;body=savedBody;hint=savedHint;
            restButton=savedRestButton;cancelButton=savedCancelButton;
            restButton.onClick.AddListener(ConfirmRest);cancelButton.onClick.AddListener(CancelRest);
            panel.SetActive(false);return;
        }
        if (uiParent == null || font == null) return;
        panel = new GameObject("EveningRestUI", typeof(RectTransform), typeof(Image));
        panel.transform.SetParent(uiParent, false);
        Place(panel.GetComponent<RectTransform>(), Vector2.zero, Vector2.one);
        panel.GetComponent<Image>().color = new Color(0,0,0,.9f);
        heading = AddText("Heading", new Vector2(.15f,.67f), new Vector2(.85f,.8f), 48);
        body = AddText("Body", new Vector2(.15f,.42f), new Vector2(.85f,.66f), 34);
        hint = AddText("Hint", new Vector2(.15f,.15f), new Vector2(.85f,.24f), 24);
        restButton = AddButton("Rest", "休息", new Vector2(.28f,.28f), new Vector2(.47f,.38f), ConfirmRest);
        cancelButton = AddButton("Cancel", "再等一下", new Vector2(.53f,.28f), new Vector2(.72f,.38f), CancelRest);
        panel.SetActive(false);
    }
    private TMP_Text AddText(string name, Vector2 min, Vector2 max, float size)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
        go.transform.SetParent(panel.transform, false);
        Place(go.GetComponent<RectTransform>(), min, max);
        var text = go.GetComponent<TextMeshProUGUI>();
        text.font = font; text.fontSize = size; text.alignment = TextAlignmentOptions.Center;
        text.color = Color.white; text.raycastTarget = false;
        return text;
    }
    private Button AddButton(string name, string label, Vector2 min, Vector2 max, UnityEngine.Events.UnityAction action)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
        go.transform.SetParent(panel.transform, false);
        Place(go.GetComponent<RectTransform>(), min, max);
        var button = go.GetComponent<Button>();
        button.targetGraphic = go.GetComponent<Image>();
        button.navigation = new Navigation { mode = Navigation.Mode.None };
        button.onClick.AddListener(action);
        var text = AddText(name + "Label", Vector2.zero, Vector2.one, 32);
        text.transform.SetParent(go.transform, false);
        Place(text.rectTransform, Vector2.zero, Vector2.one);
        text.text = label;
        return button;
    }
    private static void Place(RectTransform rect, Vector2 min, Vector2 max)
    {
        rect.anchorMin = min; rect.anchorMax = max;
        rect.offsetMin = Vector2.zero; rect.offsetMax = Vector2.zero;
    }
}
