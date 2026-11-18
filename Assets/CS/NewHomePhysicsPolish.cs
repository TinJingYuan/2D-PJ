using UnityEngine;
using UnityEngine.SceneManagement;

// Attached only to the three selected scenes. Shared character prefabs stay unchanged.
[DefaultExecutionOrder(100)]
[DisallowMultipleComponent]
public sealed class NewHomePhysicsPolish : MonoBehaviour
{
    public BoxCollider2D RationInteractionArea { get; private set; }
    private void Start()
    {
        foreach (var root in gameObject.scene.GetRootGameObjects())
        {
            foreach (var player in root.GetComponentsInChildren<PlayerMovement>(true))
            {
                var sr = player.GetComponent<SpriteRenderer>();
                var body = player.GetComponent<Rigidbody2D>();
                if (body != null)
                {
                    body.gravityScale = 0;
                    body.constraints |= RigidbodyConstraints2D.FreezeRotation;
                    body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
                }
                if (sr != null && sr.sprite != null) Character(sr);
            }
            foreach (var room in root.GetComponentsInChildren<NewHomeInteriorRoom>(true))
                ConfigureRoom(room);
            foreach (var layout in root.GetComponentsInChildren<LaborDayLayout>(true))
                if (layout.area == 2 && !layout.bakedField) ConfigureField(layout);
            foreach (var point in root.GetComponentsInChildren<NewHomeInteractionPoint>(true))
                if (point.kind == NewHomeInteractionPoint.InteractionKind.Dialogue &&
                    (point.name == "FatherInteraction" || point.name == "MotherInteraction"))
                    foreach (var sr in point.GetComponentsInChildren<SpriteRenderer>(true))
                        // Do not turn tiny debug dots into invisible NPC obstacles.
                        if (sr.enabled && sr.sprite != null && sr.name != "PlaceholderMarker") Character(sr);
        }
        Physics2D.SyncTransforms();
    }
    private static WorldYSort Sort(SpriteRenderer sr, Transform anchor, Vector3 point, int offset = 0)
    {
        var sort = sr.GetComponent<WorldYSort>();
        if (sort == null) sort = sr.gameObject.AddComponent<WorldYSort>();
        sort.groundAnchor = anchor; sort.localGroundPoint = point; sort.detailOffset = offset; sort.Apply();
        return sort;
    }
    private static void Character(SpriteRenderer sr)
    {
        var bounds = sr.sprite.bounds;
        var foot = new Vector3(bounds.center.x, bounds.min.y + bounds.size.y * .04f, 0);
        Sort(sr, sr.transform, foot);
        var solid = sr.GetComponent<BoxCollider2D>();
        if (solid != null && solid.isTrigger) solid = null;
        // Existing non-box solids are deliberately retained, not duplicated.
        if (solid == null)
            foreach (var c in sr.GetComponents<Collider2D>()) if (!c.isTrigger) return;
        if (solid == null) solid = sr.gameObject.AddComponent<BoxCollider2D>();
        solid.isTrigger = false;
        solid.size = new Vector2(bounds.size.x * .62f, bounds.size.y * .16f);
        solid.offset = new Vector2(foot.x, foot.y + solid.size.y * .5f);
    }
    private static void ConfigureRoom(NewHomeInteriorRoom room)
    {
        var preview = room.transform.Find("RoomPreview");
        if (preview == null) return;
        var bed = preview.Find("SleepingMat");
        foreach (var sr in preview.GetComponentsInChildren<SpriteRenderer>())
        {
            if (sr.name == "SleepingMat" || sr.name == "Pillow")
                Sort(sr, bed, new Vector3(0, -.5f, 0), sr.name == "Pillow" ? 1 : 0);
            else { sr.sortingLayerName = "Ground"; }
        }
        if (bed != null)
        {
            var collider = bed.GetComponent<BoxCollider2D>();
            if (collider == null) collider = bed.gameObject.AddComponent<BoxCollider2D>();
            collider.isTrigger = false; collider.size = new Vector2(.92f, .78f);
        }
        // DoorThreshold stays walkable. The original F exit point is untouched.
    }
    private void ConfigureField(LaborDayLayout layout)
    {
        var preview = layout.transform.Find("LaborDayPreview");
        if (preview == null) return;
        foreach (Transform item in preview)
        {
            if (item.name == "帶隊居民" || item.name == "工作的居民" || item.name == "監督士兵")
                foreach (var sr in item.GetComponentsInChildren<SpriteRenderer>())
                    if (sr.enabled && sr.sprite != null) Character(sr);
            if (item.name == "配給桌" && item.GetComponent<SpriteRenderer>() != null)
            {
                item.name = "RationTable";
                var sr = item.GetComponent<SpriteRenderer>();
                Sort(sr, item, new Vector3(0, -.5f, 0));
                var solid = item.GetComponent<BoxCollider2D>();
                if (solid == null) solid = item.gameObject.AddComponent<BoxCollider2D>();
                solid.isTrigger = false; solid.size = new Vector2(.94f, .85f);
                var area = item.Find("InteractionArea");
                if (area == null) { area = new GameObject("InteractionArea").transform; area.SetParent(item, false); }
                RationInteractionArea = area.GetComponent<BoxCollider2D>();
                if (RationInteractionArea == null) RationInteractionArea = area.gameObject.AddComponent<BoxCollider2D>();
                RationInteractionArea.isTrigger = true;
                // Enclose the existing 1.2-unit interaction radius; keep the original distance check.
                RationInteractionArea.size = new Vector2(2.4f / Mathf.Abs(item.lossyScale.x), 2.4f / Mathf.Abs(item.lossyScale.y));
            }
        }
        foreach (var sr in preview.GetComponentsInChildren<SpriteRenderer>(true))
            if (sr.GetComponent<WorldYSort>() == null) sr.sortingLayerName = "Ground";
        foreach (var text in preview.GetComponentsInChildren<TMPro.TextMeshPro>())
            text.GetComponent<MeshRenderer>().sortingLayerName = "Foreground";
    }
}
