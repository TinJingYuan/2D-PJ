using UnityEngine;

public class NewHomeInteractionPoint : MonoBehaviour
{
    public enum InteractionKind { Dialogue, CollectWood, DeliverWood }
    public InteractionKind kind = InteractionKind.Dialogue;
    public DialogueTextController dialogue;
    public NewHomeQuestController quest;
    [Min(0.1f)] public float interactionRadius = 1.1f;
    private bool collected;

    public bool CanInteract => isActiveAndEnabled && (kind == InteractionKind.Dialogue
        ? dialogue != null
        : quest != null && quest.useArrivalObjective && !quest.WoodDelivered &&
          (kind == InteractionKind.DeliverWood || (!collected && quest.WoodCount < quest.RequiredWood)));

    // Called by the scene controller after its distance and cutscene checks.
    public void PerformInteraction()
    {
        if (!CanInteract) return;
        if (kind == InteractionKind.Dialogue) dialogue.BeginDialogueFromBroadcast();
        else if (kind == InteractionKind.CollectWood)
        {
            if (!quest.TryCollectWood(this)) return;
            collected = true;
            gameObject.SetActive(false);
        }
        else quest.TryDeliverWood();
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = kind == InteractionKind.Dialogue ? Color.yellow : Color.green;
        Gizmos.DrawWireSphere(transform.position, interactionRadius);
    }
}
