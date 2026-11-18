using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Coordinates the arrival hint with the existing soldier dialogue and migration events.
public class StreetDay2Guidance : MonoBehaviour
{
    public DialogueTextController arrivalDialogue;
    public GameObject dialogueRoot;
    public VendorDialogueTrigger soldierInteraction;
    public Transform soldier;
    public TMP_FontAsset font;
    private const string ArrivalDone = "STREET_DAY2_GUIDANCE_DONE";
    private const string SeenFlag = "STREET_DAY2_GUIDANCE_SEEN";
    private PlayerMovement player;
    private bool originalMovement, originalInteraction, ready, migrating;
    private SceneDoorTrigger[] doors;
    private bool[] originalDoors;
    private GameObject guide;
    private TMP_Text marker;

    private void Awake()
    {
        player = FindAnyObjectByType<PlayerMovement>();
        originalMovement = player != null && player.enabled;
        originalInteraction = soldierInteraction != null && soldierInteraction.enabled;
        doors = FindObjectsByType<SceneDoorTrigger>();
        originalDoors = new bool[doors.Length];
        for (int i = 0; i < doors.Length; i++) originalDoors[i] = doors[i].enabled;
        if (soldierInteraction != null) soldierInteraction.enabled = false;
        SetMovement(false);
        CreateGuide();
    }

    private void OnEnable() { GameBroadcast.OnBroadcast += Receive; }
    private IEnumerator Start()
    {
        // Let the door place the player and shared dialogue UI finish initialization first.
        yield return null;
        if (GameFlag.Has(SeenFlag)) ready = true;
        else if (arrivalDialogue != null) arrivalDialogue.BeginDialogueFromBroadcast();
        else ready = true;
    }

    private void Receive(string message)
    {
        if (message == ArrivalDone && !migrating)
        {
            GameFlag.Set(SeenFlag);
            ready = true;
        }
        else if (message == "SOLDIER_TALK_FINISHED") migrating = true;
    }

    private void LateUpdate()
    {
        bool free = ready && !migrating && (dialogueRoot == null || !dialogueRoot.activeInHierarchy);
        SetMovement(free);
        if (soldierInteraction != null) soldierInteraction.enabled = free && originalInteraction;
        for (int i = 0; i < doors.Length; i++)
            if (doors[i] != null) doors[i].enabled = free && originalDoors[i];
        guide.SetActive(free);
        if (!free)
        {
            if (InteractionPromptUI.Instance != null) InteractionPromptUI.Instance.HidePrompt();
            return;
        }
        if (soldier == null || Camera.main == null) return;
        Vector3 point = Camera.main.WorldToViewportPoint(soldier.position + Vector3.up * 1.8f);
        bool offscreen = point.x < .12f || point.x > .88f || point.y < .12f || point.y > .82f;
        marker.text = offscreen ? (point.x < .5f ? "← 士兵在這個方向" : "士兵在這個方向 →") : "士兵\n靠近後按 F 交談";
        marker.rectTransform.anchorMin = marker.rectTransform.anchorMax = new Vector2(
            Mathf.Clamp(point.x, .12f, .88f), Mathf.Clamp(point.y, .12f, .82f));
        marker.rectTransform.anchoredPosition = Vector2.zero;
    }

    private void SetMovement(bool allow)
    {
        if (player == null) return;
        player.enabled = allow && originalMovement;
        if (allow) return;
        var body = player.GetComponent<Rigidbody2D>();
        if (body != null) body.linearVelocity = Vector2.zero;
        var animator = player.GetComponent<Animator>();
        if (animator != null) animator.SetBool("IsMoving", false);
    }

    private void CreateGuide()
    {
        guide = new GameObject("StreetDay2ObjectiveUI", typeof(Canvas), typeof(CanvasScaler));
        var canvas = guide.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 80;
        var scaler = guide.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = .5f;
        var panel = new GameObject("Objective", typeof(RectTransform), typeof(Image));
        panel.transform.SetParent(guide.transform, false);
        var rect = panel.GetComponent<RectTransform>();
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0, 1);
        rect.anchoredPosition = new Vector2(28, -28);
        rect.sizeDelta = new Vector2(760, 120);
        var background = panel.GetComponent<Image>();
        background.color = new Color(0, 0, 0, .7f);
        background.raycastTarget = false;
        var objective = MakeText("ObjectiveText", panel.transform, 30);
        objective.text = "向士兵詢問情況\n跟隨方向提示，靠近士兵後按 F 交談。";
        objective.alignment = TextAlignmentOptions.MidlineLeft;
        objective.rectTransform.anchorMin = Vector2.zero;
        objective.rectTransform.anchorMax = Vector2.one;
        objective.rectTransform.offsetMin = new Vector2(20, 10);
        objective.rectTransform.offsetMax = new Vector2(-20, -10);
        marker = MakeText("SoldierDirection", guide.transform, 30);
        marker.alignment = TextAlignmentOptions.Center;
        marker.rectTransform.sizeDelta = new Vector2(420, 100);
        guide.SetActive(false);
    }

    private TMP_Text MakeText(string objectName, Transform parent, float size)
    {
        var go = new GameObject(objectName, typeof(RectTransform), typeof(TextMeshProUGUI));
        go.transform.SetParent(parent, false);
        var text = go.GetComponent<TextMeshProUGUI>();
        text.font = font;
        text.fontSize = size;
        text.color = new Color(1, .93f, .65f);
        text.raycastTarget = false;
        return text;
    }

    private void OnDisable()
    {
        GameBroadcast.OnBroadcast -= Receive;
        if (player != null) player.enabled = originalMovement;
        if (soldierInteraction != null) soldierInteraction.enabled = originalInteraction;
        if (doors != null)
            for (int i = 0; i < doors.Length; i++)
                if (doors[i] != null) doors[i].enabled = originalDoors[i];
        if (guide != null) guide.SetActive(false);
    }
    private void OnDestroy() { if (guide != null) Destroy(guide); }
}
