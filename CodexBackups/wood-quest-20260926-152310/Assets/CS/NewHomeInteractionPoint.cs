using UnityEngine;

public class NewHomeInteractionPoint : MonoBehaviour
{
    public DialogueTextController dialogue;
    [Min(0.1f)] public float interactionRadius = 1.1f;
    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, interactionRadius);
    }
}
