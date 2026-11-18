using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;
using Stage = WarehouseRevoltController;

public static class WarehouseRevoltSetup
{
    private const string Yard = "Assets/Scenes/GrainWarehouseExterior.unity";
    private const string Storage = "Assets/Scenes/GrainWarehouseInterior.unity";
    private const string Office = "Assets/Scenes/ManagementOfficeInterior.unity";
    private const string Home = "Assets/Scenes/New Home.unity";
    private const string Art = "Assets/Art/RedDust/Stage6/";
    private const string StoryPath = "Assets/Story/WarehouseRevolt.asset";

    [MenuItem("Tools/Debug/Start Stage 6")]
    private static void DebugStart() => OfficeInfiltrationSetup.PrepareDebugStart(Yard, 3);

    [MenuItem("Tools/RedDust/Story/Build Warehouse Revolt")]
    public static void Build()
    {
        if (!SceneUiAudit.Safe() || SceneManager.sceneCount != 1) return;
        string previous = SceneManager.GetActiveScene().path;
        if (string.IsNullOrEmpty(previous)) return;
        try
        {
            if (File.Exists(Storage) || File.Exists(StoryPath) || new[] { Yard, Office, Home }.Any(HasStage))
                throw new InvalidOperationException("已有完整或部分糧倉結局配置，已保留人工調整。");

            foreach (string name in new[] { "GrainSacks", "WoodCrate", "Radio", "OpenWarehouse",
                         "Revolt_1", "Revolt_2", "Revolt_3", "Revolt_4" })
            {
                var path = Art + "TEMP_" + name + ".png";
                var importer = AssetImporter.GetAtPath(path) as TextureImporter;
                if (importer == null) throw new InvalidOperationException("缺少 " + path);
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.spritePixelsPerUnit = name == "OpenWarehouse" ? 330 : 100;
                if (name == "OpenWarehouse")
                {
                    var source = (TextureImporter)AssetImporter.GetAtPath("Assets/Art/RedDust/Stage5/GrainWarehouse_Exterior.png");
                    var settings = new TextureImporterSettings();
                    source.ReadTextureSettings(settings);
                    importer.SetTextureSettings(settings);
                }
                importer.mipmapEnabled = false;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.SaveAndReimport();
                SpriteAt(path);
            }

            var story = ScriptableObject.CreateInstance<IllustratedStory>();
            story.storyId = "WAREHOUSE_REVOLT";
            story.splitIllustrationLayout = true;
            story.pages = new[]
            {
                Page(1, "居民沿著小路來到糧倉。門已敞開，成排的麻袋堆到牆邊。有人伸手摸了摸袋口露出的米。",
                    "小明把裝運清單攤開：第一批糧食清晨就要送走，清單上沒有任何一戶居民的配給。"),
                Page(2, "管理員趕到門口，叫守衛關門，命令搬運工照原計畫裝車。",
                    "居民站在門前問：既然米就在這裡，這些天為什麼一直說沒有？"),
                Page(3, "居民堵住裝運的路，要求先清點糧袋。搬運工把車停在原地。",
                    "一名守衛放低步槍，拒絕把居民趕走。另一名守衛也沒有再上前。"),
                Page(4, "管理員帶人退回道路另一端。那天，裝糧的車沒有離開聚落。",
                    "接下來幾天，居民輪流看守糧倉，按戶清點糧食。管理所的命令再也沒有人來傳。")
            };
            AssetDatabase.CreateAsset(story, StoryPath);

            BuildStorage();
            BuildYard(story);
            BuildHome();
            BuildOffice();
            if (!EditorBuildSettings.scenes.Any(s => s.path == Storage))
                EditorBuildSettings.scenes = EditorBuildSettings.scenes.Append(new EditorBuildSettingsScene(Storage, true)).ToArray();
            AssetDatabase.SaveAssets();
            Debug.Log("[Warehouse Revolt] Configured four areas and four illustrated pages.");
        }
        finally { EditorSceneManager.OpenScene(previous); }
    }

    private static bool HasStage(string path)
    {
        var scene = EditorSceneManager.OpenPreviewScene(path);
        try { return Find<Stage>(scene) != null; }
        finally { EditorSceneManager.ClosePreviewScene(scene); }
    }

    private static void BuildStorage()
    {
        var template = EditorSceneManager.OpenScene(Office);
        if (!EditorSceneManager.SaveScene(template, Storage, true))
            throw new InvalidOperationException("無法複製管理所室內基底。");
        var scene = EditorSceneManager.OpenScene(Storage);
        var office = Find<OfficeInfiltrationController>(scene);
        var stage = Attach(Stage.Area.Storage, office.home, office.dialogue, office.transition, office.objective, new Vector2(0, -2.1f));
        stage.documentGroup = office.documentGroup;
        stage.documentImage = office.documentImage;
        stage.transferDocument = SpriteAt("Assets/Art/RedDust/Office/TransferDetail.asset");
        office.stageWorld.SetActive(true);
        foreach (var point in office.stagePoints) Object.DestroyImmediate(point.gameObject);
        Object.DestroyImmediate(office);
        var hud = Find<CultivationPresentation>(scene);
        if (hud != null)
        {
            hud.sceneChapter = "糧倉";
            PrefabUtility.RecordPrefabInstancePropertyModifications(hud);
        }
        for (int i = 0; i < 5; i++)
        {
            float y = .15f + (i % 2) * .9f;
            float x = -4.45f + i * .63f;
            var pos = new Vector2(x, y);
            Prop(stage, "GrainSacks_" + i, Temp("GrainSacks"), pos, 1.25f, new Vector2(.82f, .35f));
        }
        Prop(stage, "ReserveSacks", Temp("GrainSacks"), new Vector2(.4f, 1.45f), 1.65f, new Vector2(1.3f, .45f));
        Prop(stage, "CargoCrate", Temp("WoodCrate"), new Vector2(2.2f, .35f), .8f, new Vector2(.65f, .42f));
        Prop(stage, "CargoSacks", Temp("GrainSacks"), new Vector2(2.5f, 1.5f), 1.35f, new Vector2(1.05f, .42f));
        Prop(stage, "ShippingPapers", stage.transferDocument, new Vector2(3.8f, 1.84f), .53f, Vector2.zero);
        Points(stage,
            Point(stage, Stage.Action.Grain, new Vector2(-3.5f, -.55f)),
            Point(stage, Stage.Action.Papers, new Vector2(3.85f, 1.12f)),
            Point(stage, Stage.Action.Exit, new Vector2(0, -2.8f), .75f));
        stage.home.interactionPoints = stage.points;
        Save(scene);
    }

    private static void BuildYard(IllustratedStory story)
    {
        var scene = EditorSceneManager.OpenScene(Yard);
        var truth = Find<TruthInvestigationController>(scene);
        var stage = Attach(Stage.Area.Yard, truth.home, truth.dialogue, truth.transition, truth.objective, new Vector2(-4.5f, -.85f));
        stage.returnSpawn = Anchor(stage.stageWorld.transform, "WarehouseReturnSpawn", new Vector2(2.12f, -.7f));
        stage.warehouse = truth.world.GetComponentsInChildren<SpriteRenderer>(true).Single(r => r.name == "Warehouse_Visual");
        stage.openWarehouse = Temp("OpenWarehouse");
        stage.uprising = story;
        var morning = EditorSceneManager.OpenScene(WeeksLaterStorySetup.ScenePath, OpenSceneMode.Additive);
        try
        {
            var source = Find<IllustratedStoryPlayer>(morning);
            var copy = Object.Instantiate(source.gameObject);
            SceneManager.MoveGameObjectToScene(copy, scene);
            copy.name = "WarehouseRevoltIllustratedCanvas";
            stage.storyPlayer = copy.GetComponent<IllustratedStoryPlayer>();
            stage.storyPlayer.onCompleted = new UnityEngine.Events.UnityEvent();
            stage.storyPlayer.player = stage.home.player;
        }
        finally { EditorSceneManager.CloseScene(morning, true); }

        var porter = SpriteAt("Assets/Art/RedDust/Stage3/ResidentFront_A.asset");
        var resident = SpriteAt("Assets/Art/RedDust/Stage3/ResidentFront_B.asset");
        Prop(stage, "Porter", porter, new Vector2(-3.65f, -.1f), .48f, new Vector2(.33f, .22f));
        Prop(stage, "WitnessResident", resident, new Vector2(4.85f, -1.6f), .48f, new Vector2(.33f, .22f));
        Points(stage,
            Point(stage, Stage.Action.Key, new Vector2(-3.65f, -.58f)),
            Point(stage, Stage.Action.Door, new Vector2(2.12f, -.25f)),
            Point(stage, Stage.Action.Witness, new Vector2(4.85f, -2.02f)),
            Point(stage, Stage.Action.ShowEvidence, new Vector2(2.12f, -.25f)),
            Point(stage, Stage.Action.GoHome, new Vector2(-6.8f, -2.8f)));
        Save(scene);
    }

    private static void BuildHome()
    {
        var scene = EditorSceneManager.OpenScene(Home);
        var old = Find<OfficeInfiltrationController>(scene);
        var truth = Find<TruthInvestigationController>(scene);
        var stage = Attach(Stage.Area.Settlement, old.home, old.dialogue, old.transition, old.objective, new Vector2(-.8f, -2.4f));
        stage.hideOnArrival = old.legacyPeople.Concat(old.closedGate).Append(old.stageWorld).Append(truth.world)
            .Where(go => go != null).Distinct().ToArray();
        Points(stage, Point(stage, Stage.Action.OfficeDoor, new Vector2(5.7f, 1.05f)));
        Save(scene);
    }

    private static void BuildOffice()
    {
        var scene = EditorSceneManager.OpenScene(Office);
        var office = Find<OfficeInfiltrationController>(scene);
        var stage = Attach(Stage.Area.Office, office.home, office.dialogue, office.transition, office.objective, new Vector2(0, -2.1f));
        Prop(stage, "Radio_Visual", Temp("Radio"), new Vector2(-2.9f, 2.15f), .92f, Vector2.zero);
        Points(stage, Point(stage, Stage.Action.Radio, new Vector2(-2.9f, 1.15f)));
        Save(scene);
    }

    private static Stage Attach(Stage.Area area, NewHomeSceneController home, DialogueTextController dialogue,
        ChapterEndingController transition, TMPro.TMP_Text objective, Vector2 spawn)
    {
        var stage = home.gameObject.AddComponent<Stage>();
        stage.area = area;
        stage.home = home;
        stage.transition = transition;
        stage.dialogue = dialogue;
        stage.objective = objective;
        stage.hideOnArrival = Array.Empty<GameObject>();
        stage.stageWorld = new GameObject("WarehouseRevoltWorld");
        stage.spawn = Anchor(stage.stageWorld.transform, "Spawn", spawn);
        return stage;
    }

    private static void Points(Stage stage, params NewHomeInteractionPoint[] points)
    {
        stage.points = points;
        stage.stageWorld.SetActive(false);
    }

    private static NewHomeInteractionPoint Point(Stage stage, Stage.Action action, Vector2 pos, float radius = .95f)
    {
        var point = Anchor(stage.stageWorld.transform, action + "Interaction", pos).gameObject.AddComponent<NewHomeInteractionPoint>();
        point.warehouseStory = stage;
        point.warehouseAction = action;
        point.interactionRadius = radius;
        return point;
    }

    private static void Prop(Stage stage, string name, Sprite sprite, Vector2 pos, float width, Vector2 footprint)
    {
        var anchor = Anchor(stage.stageWorld.transform, name, pos);
        var art = Anchor(anchor, name + "_Art", pos);
        var renderer = art.gameObject.AddComponent<SpriteRenderer>();
        renderer.sprite = sprite;
        renderer.sharedMaterial = stage.home.player.GetComponent<SpriteRenderer>().sharedMaterial;
        var scale = width / sprite.bounds.size.x;
        art.localScale = Vector3.one * scale;
        art.position -= new Vector3(sprite.bounds.center.x, sprite.bounds.min.y, 0) * scale;
        var sort = art.gameObject.AddComponent<WorldYSort>();
        sort.groundAnchor = anchor;
        sort.Apply();
        if (footprint != Vector2.zero)
            anchor.gameObject.AddComponent<BoxCollider2D>().size = footprint;
    }

    private static Transform Anchor(Transform parent, string name, Vector2 position)
    {
        var obj = new GameObject(name);
        obj.transform.SetParent(parent, false);
        obj.transform.position = position;
        return obj.transform;
    }

    private static IllustratedStory.Page Page(int number, params string[] lines) =>
        new IllustratedStory.Page { illustration = Temp("Revolt_" + number), dialogueLines = lines };

    private static Sprite Temp(string name) => SpriteAt(Art + "TEMP_" + name + ".png");
    private static Sprite SpriteAt(string path) => AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().First();
    private static T Find<T>(Scene scene) where T : Component =>
        scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<T>(true)).FirstOrDefault();

    private static void Save(Scene scene)
    {
        EditorSceneManager.MarkSceneDirty(scene);
        if (!EditorSceneManager.SaveScene(scene))
            throw new InvalidOperationException("無法保存 " + scene.path);
    }
}
