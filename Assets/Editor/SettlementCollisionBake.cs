using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class SettlementCollisionBake
{
    [MenuItem("Tools/RedDust/Story/Bake Assembly Physical Props")]
    private static void Bake()
    {
        if (!SceneUiAudit.Safe()) return;
        string previous = SceneManager.GetActiveScene().path;
        var scene = EditorSceneManager.OpenScene("Assets/Scenes/New Home Assembly.unity");
        var layout = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<LaborDayLayout>(true)).Single();
        var serialized = new SerializedObject(layout);
        var saved = serialized.FindProperty("savedSettlement");
        if (saved.objectReferenceValue != null)
        {
            Debug.Log("[Assembly collision] Saved objects already exist.");
            return;
        }

        var preview = layout.transform.Find("LaborDayPreview");
        if (preview == null) throw new System.InvalidOperationException("Assembly preview not available.");
        var root = Object.Instantiate(preview.gameObject, layout.transform);
        root.name = "AssemblyPhysicalProps";
        foreach (var child in root.GetComponentsInChildren<Transform>(true))
            child.gameObject.hideFlags = HideFlags.None;

        // The flat gathering mark is navigation feedback, not a physical prop.
        var marker = root.transform.Find("集合站位");
        if (marker != null) Object.DestroyImmediate(marker.gameObject);
        int count = 0;
        foreach (var renderer in root.GetComponentsInChildren<SpriteRenderer>(true))
        {
            if (!renderer.enabled || renderer.sprite == null) continue;
            bool sign = renderer.name.EndsWith("_Art");
            var bounds = renderer.sprite.bounds;
            float sx = Mathf.Abs(renderer.transform.lossyScale.x);
            float sy = Mathf.Abs(renderer.transform.lossyScale.y);
            var solid = renderer.gameObject.AddComponent<BoxCollider2D>();
            solid.size = new Vector2((sign ? .28f : .27f) / sx, (sign ? .19f : .18f) / sy);
            solid.offset = new Vector2(bounds.center.x, bounds.min.y + solid.size.y * .5f);
            var sorter = renderer.gameObject.AddComponent<WorldYSort>();
            sorter.groundAnchor = renderer.transform;
            sorter.localGroundPoint = new Vector3(bounds.center.x, bounds.min.y);
            sorter.Apply();
            count++;
        }

        var player = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<PlayerMovement>(true)).First();
        var playerSort = player.GetComponent<WorldYSort>() ?? player.gameObject.AddComponent<WorldYSort>();
        playerSort.groundAnchor = player.transform;
        playerSort.localGroundPoint = new Vector3(0, -1.7066f);
        playerSort.Apply();
        PrefabUtility.RecordPrefabInstancePropertyModifications(playerSort);
        layout.enabled = false;
        serialized.Update();
        saved.objectReferenceValue = root;
        serialized.ApplyModifiedPropertiesWithoutUndo();
        layout.enabled = true;
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        if (!string.IsNullOrEmpty(previous) && previous != scene.path) EditorSceneManager.OpenScene(previous);
        Debug.Log("[Assembly collision] Saved " + count + " physical sprite footprints.");
    }
}
