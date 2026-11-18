using System.Collections;
using UnityEngine;

// Local scene coordination; does not change shared player or dialogue scripts.
[DefaultExecutionOrder(-200)]
public class NewHomeSceneController : MonoBehaviour
{
    public PlayerMovement player;
    public ChapterEndingController opening;
    public NewHomeArrivalController arrival;
    public NewHomeTravelController travel;
    public GameObject dialogueRoot;
    public InteractionPromptUI prompt;
    public Sprite promptSprite;
    public NewHomeInteractionPoint[] interactionPoints;
    public bool openingFinished;
    private Rigidbody2D body;
    private Animator animator;
    private bool originalMovement, originalSimulation, locked;

    private void Awake()
    {
        openingFinished = false;
        if (player == null) return;
        body = player.GetComponent<Rigidbody2D>();
        animator = player.GetComponent<Animator>();
        originalMovement = player.enabled;
        originalSimulation = body != null && body.simulated;
        SetLocked(true);
    }

    private IEnumerator Start()
    {
        // Also supports pressing Play directly in New Home without a pending broadcast.
        yield return null;
        if (travel != null) yield return travel.EnterScene();
        else if (TryPrepareWarehouseStory(out var warehouse)) yield return warehouse.RevealArrival();
        else if (TryGetComponent<OfficeInfiltrationController>(out var office) && office.PrepareIndoorArrival())
            yield return office.RevealIndoorArrival();
        else if (TryGetComponent<TruthInvestigationController>(out var truth) && truth.PrepareStandaloneArrival())
            yield return truth.RevealArrival();
        else if (arrival != null) arrival.BeginAnnouncement();
        else if (opening != null) opening.PlayOpening();
        else FinishOpening();
    }

    public bool TryPrepareWarehouseStory(out WarehouseRevoltController warehouse)
    {
        warehouse = GetComponent<WarehouseRevoltController>();
        return warehouse != null && warehouse.isActiveAndEnabled && warehouse.PrepareArrival();
    }

    public void BeginCutscene()
    {
        openingFinished = false;
        SetLocked(true);
        if (prompt != null) prompt.HidePrompt();
    }

    public void FinishOpening() { openingFinished = true; }

    private void Update()
    {
        bool busy = !openingFinished || (dialogueRoot != null && dialogueRoot.activeInHierarchy);
        SetLocked(busy);
        if (busy || player == null)
        {
            if (prompt != null) prompt.HidePrompt();
            return;
        }
        NewHomeInteractionPoint nearest = null;
        float distance = float.MaxValue;
        foreach (var point in interactionPoints ?? System.Array.Empty<NewHomeInteractionPoint>())
        {
            if (point == null || !point.isActiveAndEnabled || !point.CanInteract) continue;
            float d = Vector2.Distance(player.transform.position, point.transform.position);
            if (d <= point.interactionRadius && d < distance) { nearest = point; distance = d; }
        }
        if (nearest == null) { if (prompt != null) prompt.HidePrompt(); return; }
        if (prompt != null) prompt.ShowPrompt(promptSprite, nearest.transform);
        if (StoryInput.TryInteract()) Interact(nearest);
    }

    public void Interact(NewHomeInteractionPoint point)
    {
        if (!openingFinished || player == null || point == null || !point.isActiveAndEnabled || !point.CanInteract) return;
        if (dialogueRoot != null && dialogueRoot.activeInHierarchy) return;
        if (Vector2.Distance(player.transform.position, point.transform.position) > point.interactionRadius) return;
        if (prompt != null) prompt.HidePrompt();
        if (point.kind == NewHomeInteractionPoint.InteractionKind.Dialogue) SetLocked(true);
        point.PerformInteraction();
    }

    private void SetLocked(bool value)
    {
        if (player == null || locked == value) return;
        locked = value;
        player.enabled = value ? false : originalMovement;
        if (body != null) { body.linearVelocity = Vector2.zero; body.simulated = value ? false : originalSimulation; }
        if (value && animator != null) animator.SetBool("IsMoving", false);
    }

    private void OnDisable() { SetLocked(false); }
}
