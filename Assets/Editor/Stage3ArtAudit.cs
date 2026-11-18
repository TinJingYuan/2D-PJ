using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class Stage3ArtAudit
{
    [MenuItem("Tools/RedDust/Story/Audit Stage 3 Art")]
    public static void Audit()
    {
        if (!SceneUiAudit.Safe()) return;
        string previous = SceneManager.GetActiveScene().path;
        var log = new StringBuilder();
        foreach (var name in new[]{"New Home","New Home Interior","New Home Morning","New Home Assembly","Cultivation Area"})
        {
            var scene = EditorSceneManager.OpenScene("Assets/Scenes/" + name + ".unity");
            log.AppendLine("SCENE " + scene.path);
            foreach (var root in scene.GetRootGameObjects())
            {
                foreach (var grid in root.GetComponentsInChildren<Grid>(true)) log.AppendLine("GRID " + SceneUiAudit.PathOf(grid) + " cell=" + grid.cellSize);
                foreach (var sr in root.GetComponentsInChildren<SpriteRenderer>(true))
                {
                    if (sr.sprite == null) continue;
                    var sprite = sr.sprite; string path = AssetDatabase.GetAssetPath(sprite);
                    var importer = AssetImporter.GetAtPath(path) as TextureImporter;
                    log.AppendLine($"SPRITE {SceneUiAudit.PathOf(sr)} | asset={path}#{sprite.name} rect={sprite.rect} PPU={sprite.pixelsPerUnit} pivot={sprite.pivot} | position={sr.transform.position} scale={sr.transform.lossyScale} bounds={sr.bounds.size} layer={sr.sortingLayerName}/{sr.sortingOrder} material={sr.sharedMaterial?.name} color={sr.color} active={sr.gameObject.activeInHierarchy} saved={(sr.hideFlags & HideFlags.DontSave)==0 && (sr.gameObject.hideFlags & HideFlags.DontSave)==0} filter={sprite.texture.filterMode} compression={importer?.textureCompression}");
                }
                foreach (var p in root.GetComponentsInChildren<NewHomeInteractionPoint>(true)) log.AppendLine($"POINT {SceneUiAudit.PathOf(p)} pos={p.transform.position} radius={p.interactionRadius} action={p.missingAction}");
                foreach (var anim in root.GetComponentsInChildren<Animator>(true)) log.AppendLine("ANIM " + SceneUiAudit.PathOf(anim) + " " + AssetDatabase.GetAssetPath(anim.runtimeAnimatorController));
            }
        }
        Directory.CreateDirectory("/private/tmp/reddust-stage3-polish");File.WriteAllText("/private/tmp/reddust-stage3-polish/art-audit.txt",log.ToString());
        EditorSceneManager.OpenScene(previous); Debug.Log("Stage 3 art audit saved; five Scenes read, none saved.");
    }
}
