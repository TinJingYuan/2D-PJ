using UnityEngine;

public class NewHomeInteractionPoint : MonoBehaviour
{
    public enum InteractionKind { Dialogue, CollectWood, DeliverWood, Rest, Travel }
    public InteractionKind kind = InteractionKind.Dialogue;
    public DialogueTextController dialogue;
    public NewHomeQuestController quest;
    public NewHomeEveningController evening;
    public NewHomeTravelController travel;
    [Min(0.1f)] public float interactionRadius = 1.1f;
    public ParentsMissingController missingStory;
    public ParentsMissingController.Action missingAction;
    public OfficeInfiltrationController officeStory;
    public OfficeInfiltrationController.Action officeAction;
    public TruthInvestigationController truthStory;
    public TruthInvestigationController.Action truthAction;
    public WarehouseRevoltController warehouseStory;
    public WarehouseRevoltController.Action warehouseAction;
    public string StoryPrompt => warehouseStory != null ? warehouseStory.Label(warehouseAction) : truthStory != null ? truthStory.Label(truthAction) : officeStory != null ? officeStory.Label(officeAction) : missingStory != null && ParentsMissingController.Active ? missingStory.Label(missingAction) : null;
    private bool collected;

    public bool CanInteract => isActiveAndEnabled && (warehouseStory != null ? warehouseStory.CanUse(warehouseAction) : truthStory != null ? truthStory.CanUse(truthAction) : officeStory != null ? officeStory.CanUse(officeAction) : missingStory != null && ParentsMissingController.Active
        ? missingStory.CanUse(missingAction) : LegacyCanInteract);
    private bool LegacyCanInteract => (kind == InteractionKind.Dialogue
        ? dialogue != null
        : kind == InteractionKind.Travel ? travel != null && travel.CanTravel
        : kind == InteractionKind.Rest ? evening != null && evening.CanRest
        : quest != null && quest.useArrivalObjective && !quest.WoodDelivered &&
          (kind == InteractionKind.DeliverWood || (!collected && quest.WoodCount < quest.RequiredWood)));

    // Called by the scene controller after its distance and cutscene checks.
    public void PerformInteraction()
    {
        if (!CanInteract) return;
        if (warehouseStory != null) { warehouseStory.Perform(warehouseAction); return; }
        if (truthStory != null) { truthStory.Perform(truthAction); return; }
        if (officeStory != null) { officeStory.Perform(officeAction); return; }
        if (missingStory != null && ParentsMissingController.Active) { missingStory.Perform(missingAction, travel); return; }
        if (kind == InteractionKind.Dialogue) dialogue.BeginDialogueFromBroadcast();
        else if (kind == InteractionKind.CollectWood)
        {
            if (!quest.TryCollectWood(this)) return;
            collected = true;
            gameObject.SetActive(false);
        }
        else if (kind == InteractionKind.Rest) evening.OpenRestChoice();
        else if (kind == InteractionKind.Travel) travel.Travel();
        else quest.TryDeliverWood();
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = kind == InteractionKind.Dialogue ? Color.yellow : Color.green;
        Gizmos.DrawWireSphere(transform.position, interactionRadius);
    }
}
