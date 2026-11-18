using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class InteractionPromptUI : MonoBehaviour
{
    public static InteractionPromptUI Instance;

    [Header("提示圖片")]
    [SerializeField] private Image promptImage;

    [Header("跟隨目標的世界偏移")]
    [SerializeField] private Vector3 worldOffset = new Vector3(0f, 1.2f, 0f);

    // The settlement HUD uses the same selected target for its prompt.
    public Transform CurrentTarget => isShowing ? currentTarget : null;
    private Transform currentTarget;
    private Camera mainCam;
    private readonly HashSet<WorldInteractionTrigger> triggers = new HashSet<WorldInteractionTrigger>();
    private WorldInteractionTrigger currentTrigger;
    private ChapterEndingController[] transitions;
    private PlayerMovement player;

    internal void Register(WorldInteractionTrigger point) => triggers.Add(point);

    internal void Unregister(WorldInteractionTrigger point)
    {
        triggers.Remove(point);
        if (point != currentTrigger) return;
        currentTrigger = null;
        HidePrompt();
    }

    private void Start()
    {
        player = FindAnyObjectByType<PlayerMovement>();
        transitions = FindObjectsByType<ChapterEndingController>();
    }

    private void SelectWorldInteraction()
    {
        if (triggers.Count == 0) return;
        if (StoryInput.WorldBlocked || (player != null && !player.isActiveAndEnabled))
        {
            HidePrompt();
            return;
        }

        foreach (var transition in transitions)
        {
            if (transition != null && transition.IsCoveringWorld)
            {
                HidePrompt();
                return;
            }
        }

        WorldInteractionTrigger nearest = null;
        float distance = float.PositiveInfinity;
        foreach (var point in triggers)
        {
            if (point == null || !point.IsCandidate || point.DistanceSquared >= distance) continue;
            nearest = point;
            distance = point.DistanceSquared;
        }

        currentTrigger = nearest;
        if (nearest == null)
        {
            HidePrompt();
            return;
        }

        ShowPrompt(nearest.PromptSprite, nearest.transform);
        if (StoryInput.TryInteract())
        {
            HidePrompt();
            nearest.Interact();
        }
    }
    private bool isShowing = false;

    private void Awake()
    {
        if (Instance == null)
            Instance = this;
        else
        {
            Destroy(gameObject);
            return;
        }

        mainCam = Camera.main;
        HidePrompt();
    }

    private void LateUpdate()
    {
        SelectWorldInteraction();
        if (!isShowing || currentTarget == null || promptImage == null)
            return;

        if (mainCam == null)
            mainCam = Camera.main;

        if (mainCam == null)
            return;

        Vector3 worldPos = currentTarget.position + worldOffset;
        Vector3 screenPos = mainCam.WorldToScreenPoint(worldPos);

        promptImage.rectTransform.position = screenPos;
    }

    public void ShowPrompt(Sprite sprite, Transform target)
    {
        if (promptImage == null || sprite == null || target == null)
            return;

        currentTarget = target;
        promptImage.sprite = sprite;
        promptImage.gameObject.SetActive(true);
        isShowing = true;
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    public void HidePrompt()
    {
        currentTarget = null;
        isShowing = false;

        if (promptImage != null)
            promptImage.gameObject.SetActive(false);
    }
}