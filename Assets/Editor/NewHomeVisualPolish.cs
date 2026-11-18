using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// Furniture only; does not recreate the room, quest points, or interaction controllers.
public static class NewHomeVisualPolish
{
    const string BedPath="Assets/Art/RedDust/Props/NewHome_Bed.png";
    const string DoorPath="Assets/Art/RedDust/Props/NewHome_Doorway.png";
    [MenuItem("Tools/RedDust/Apply Saved Interior Furniture")]
    public static void Apply()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode)return;
        for(int i=0;i<SceneManager.sceneCount;i++)
            if(SceneManager.GetSceneAt(i).isDirty){Debug.LogWarning("Save open scenes before furniture polish; existing changes preserved.");return;}
        var bed=Import(BedPath,new Vector2(.51832f,.47576f));
        var door=Import(DoorPath,new Vector2(.51042f,.03418f));
        if(bed==null || door==null){Debug.LogError("Furniture art missing; scene configuration untouched.");return;}
        foreach(var path in new[]{"Assets/Scenes/New Home Interior.unity","Assets/Scenes/New Home Morning.unity"})
        {
            var scene=EditorSceneManager.OpenScene(path,OpenSceneMode.Single);
            var room=Object.FindAnyObjectByType<NewHomeInteriorRoom>();
            if(room==null){Debug.LogWarning("Room missing: "+path);continue;}
            if(room.transform.Find("InteriorFurniture")!=null){Debug.Log("Existing furniture preserved: "+path);continue;}
            var container=new GameObject("InteriorFurniture");container.transform.SetParent(room.transform,false);
            var bedBase=new GameObject("SleepingMat");bedBase.transform.SetParent(container.transform,false);bedBase.transform.localPosition=new Vector3(3,1.2f,0);
            var solid=bedBase.AddComponent<BoxCollider2D>();solid.isTrigger=false;solid.size=new Vector2(2.208f,1.17f);
            AddArt("NewHome_Bed_Art",bedBase.transform,bed,2.4f/(1611f/100f),bedBase.transform,new Vector3(0,-.75f,0));
            var doorway=new GameObject("Doorway");doorway.transform.SetParent(container.transform,false);doorway.transform.localPosition=new Vector3(0,-2.8f,0);
            AddArt("NewHome_Doorway_Art",doorway.transform,door,1.65f/(973f/100f),doorway.transform,Vector3.zero);
            room.bakedFurniture=true;
            // Remove only the old preview; the room component recreates its unchanged floor/walls.
            var preview=room.transform.Find("RoomPreview");
            if(preview!=null)Object.DestroyImmediate(preview.gameObject);
            var wasEnabled=room.enabled;room.enabled=false;room.enabled=wasEnabled;
            foreach(var root in scene.GetRootGameObjects())
                foreach(var point in root.GetComponentsInChildren<NewHomeInteractionPoint>(true))
                    if(point.name=="SleepingMatInteraction" || point.name=="ExitToNewHome")
                    {
                        var label=point.transform.Find("Label");
                        if(label!=null)foreach(var renderer in label.GetComponentsInChildren<Renderer>(true))renderer.enabled=false;
                    }
            EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
            Debug.Log("INTERIOR FURNITURE SAVED: "+path+"; original bed/exit points untouched; bed solid footprint retained.");
        }
        AssetDatabase.SaveAssets();
    }
    static Sprite Import(string path,Vector2 pivot)
    {
        var importer=AssetImporter.GetAtPath(path) as TextureImporter;if(importer==null)return null;
        if(importer.userData.Contains("RedDustInteriorFurnitureV1"))return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        importer.textureType=TextureImporterType.Sprite;importer.spriteImportMode=SpriteImportMode.Single;
        importer.spritePixelsPerUnit=100;importer.alphaIsTransparency=true;importer.mipmapEnabled=false;
        importer.filterMode=FilterMode.Bilinear;importer.textureCompression=TextureImporterCompression.Uncompressed;importer.maxTextureSize=2048;
        var settings=new TextureImporterSettings();importer.ReadTextureSettings(settings);
        settings.spriteAlignment=(int)SpriteAlignment.Custom;settings.spritePivot=pivot;settings.spriteMeshType=SpriteMeshType.FullRect;
        importer.SetTextureSettings(settings);importer.userData += "\nRedDustInteriorFurnitureV1";importer.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }
    static void AddArt(string name,Transform parent,Sprite sprite,float scale,Transform ground,Vector3 contact)
    {
        var go=new GameObject(name,typeof(SpriteRenderer),typeof(WorldYSort));go.transform.SetParent(parent,false);go.transform.localScale=Vector3.one*scale;
        var renderer=go.GetComponent<SpriteRenderer>();renderer.sprite=sprite;renderer.color=Color.white;renderer.sortingLayerName="World";
        var sort=go.GetComponent<WorldYSort>();sort.groundAnchor=ground;sort.localGroundPoint=contact;sort.Apply();
    }
    [MenuItem("Tools/RedDust/Open Labor Day Start")]
    public static void OpenMorning()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode)return;
        for(int i=0;i<SceneManager.sceneCount;i++)if(SceneManager.GetSceneAt(i).isDirty)return;
        EditorSceneManager.OpenScene("Assets/Scenes/New Home Morning.unity",OpenSceneMode.Single);
    }
}
