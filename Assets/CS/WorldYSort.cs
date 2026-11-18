using UnityEngine;

// Stable ground-contact anchor, independent of animation frame dimensions.
[DisallowMultipleComponent]
public sealed class WorldYSort : MonoBehaviour
{
    public Transform groundAnchor;
    public Vector3 localGroundPoint;
    public int detailOffset;
    private SpriteRenderer target;
    private void LateUpdate() { Apply(); }
    public void Apply()
    {
        if (target == null) target = GetComponent<SpriteRenderer>();
        if (target == null) return;
        var anchor = groundAnchor != null ? groundAnchor : transform;
        target.sortingLayerName = "World";
        target.sortingOrder = Mathf.Clamp(Mathf.RoundToInt(-anchor.TransformPoint(localGroundPoint).y * 100) * 2 + detailOffset, -32000, 32000);
    }
}
