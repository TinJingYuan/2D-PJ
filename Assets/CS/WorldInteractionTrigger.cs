using UnityEngine;

// The existing scene prompt picks one target from the overlapping trigger volumes.
public abstract class WorldInteractionTrigger : MonoBehaviour
{
    [SerializeField] protected string playerTag = "Player";
    [SerializeField] protected Sprite fPromptSprite;
    private Collider2D player;

    internal bool IsCandidate => isActiveAndEnabled && player != null && player.gameObject.activeInHierarchy && Available;
    internal float DistanceSquared => ((Vector2)(transform.position - player.transform.position)).sqrMagnitude;
    internal Sprite PromptSprite => fPromptSprite;
    protected abstract bool Available { get; }
    internal abstract void Interact();

    protected void OnTriggerEnter2D(Collider2D other) => OnTriggerStay2D(other);

    protected void OnTriggerStay2D(Collider2D other)
    {
        if (!isActiveAndEnabled || !other.CompareTag(playerTag)) return;
        player = other;
        if (InteractionPromptUI.Instance != null) InteractionPromptUI.Instance.Register(this);
    }

    protected void OnTriggerExit2D(Collider2D other)
    {
        if (player == other) Leave();
    }

    protected void OnDisable() => Leave();

    private void Leave()
    {
        player = null;
        if (InteractionPromptUI.Instance != null) InteractionPromptUI.Instance.Unregister(this);
    }
}
