using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

public static class TruthInvestigationSetup
{
    internal const string Settlement = "Assets/Scenes/New Home.unity";
    private const string Template = "Assets/Scenes/ManagementOfficeInterior.unity";
    private const string Forest = "Assets/Scenes/ForestEdgeClearing.unity";
    private const string Warehouse = "Assets/Scenes/GrainWarehouseExterior.unity";
    private const string Art = "Assets/Art/RedDust/";

    private static T Find<T>(Scene scene) where T : Component =>
        scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<T>(true)).FirstOrDefault();

    [MenuItem("Tools/RedDust/Story/Build Stage 5 Truth Investigation")]
    public static void Build()
    {
        if (!SceneUiAudit.Safe()) return;
        string previous = SceneManager.GetActiveScene().path;
        if (string.IsNullOrEmpty(previous)) return;
        var outside = EditorSceneManager.OpenScene(Settlement);
        if (Find<TruthInvestigationController>(outside) != null ||
            AssetDatabase.LoadAssetAtPath<SceneAsset>(Forest) != null ||
            AssetDatabase.LoadAssetAtPath<SceneAsset>(Warehouse) != null)
        {
            Debug.LogWarning("第五階段已有場景或部分配置，建置工具保留現有編輯。");
            EditorSceneManager.OpenScene(previous);
            return;
        }

        var labor = EditorSceneManager.OpenScene("Assets/Scenes/Cultivation Area.unity");
        var background = labor.GetRootGameObjects().Single(root => root.name == "new home_0")
            .GetComponent<SpriteRenderer>().sprite;
        var porter = Sprite(Art + "Stage3/ResidentFront_A.asset");
        var sign = Sprite(Art + "Signs/Direction_Sign.png");
        var logs = Sprite(Art + "Props/Wood_B.png");
        var hut = Sprite(Art + "Props/Residence_Hut.png");
        var soilA = Sprite("Assets/LaborDayAssets/Clearing/Clearing_Soil_A.png");
        var soilB = Sprite("Assets/LaborDayAssets/Clearing/Clearing_Soil_B.png");
        var notice = Sprite(Art + "Stage3/NoticeBoardTrimmed.asset");

        var forest = CreateArea(Forest, TruthInvestigationController.Area.Clearing, background, new Vector2(-5.7f, -2.45f));
        Visual(forest, "MoundA_Visual", soilA, new Vector2(-.7f, 1.1f), 1.65f, .88f, "Ground");
        Visual(forest, "MoundB_Visual", soilB, new Vector2(1.1f, 1.18f), 1.65f, .88f, "Ground");
        Visual(forest, "Porter_Visual", porter, new Vector2(-1.9f, 1.2f), .82f, .95f);
        Visual(forest, "WarehouseRoadSign", sign, new Vector2(6.4f, -1.5f), .8f, .85f);
        Visual(forest, "SettlementRoadSign", sign, new Vector2(-6.7f, -2.5f), .8f, .85f).flipX = true;
        SetPoints(forest,
            Point(forest, "FatherMoundInteraction", new Vector2(-.52f, .90f), TruthInvestigationController.Action.Mounds, .78f),
            Point(forest, "MotherMoundInteraction", new Vector2(.82f, .96f), TruthInvestigationController.Action.MotherMound, .78f),
            Point(forest, "WarehousePath", new Vector2(6.4f, -2.1f), TruthInvestigationController.Action.WarehousePath),
            Point(forest, "BackToSettlement", new Vector2(-6.8f, -2.8f), TruthInvestigationController.Action.Back, .65f));
        Save(forest.gameObject.scene);

        var depot = CreateArea(Warehouse, TruthInvestigationController.Area.Warehouse, background, new Vector2(-5.7f, -2.45f));
        Visual(depot, "Warehouse_Visual", hut, new Vector2(1.15f, .45f), 5.2f, 2.9f);
        Visual(depot, "ClosedDoor_Visual", notice, new Vector2(2.12f, .42f), .85f, .9f).sortingOrder = 4;
        Solid(depot.world.transform, "WarehouseFootprint", new Vector2(1.15f, 1.16f), new Vector2(4.5f, 1.5f));
        Visual(depot, "TransferNotice_Visual", notice, new Vector2(4.6f, -.18f), .78f, .95f);
        Visual(depot, "Cargo_Visual", logs, new Vector2(-1.75f, .72f), 1.28f, .72f);
        Solid(depot.world.transform, "CargoFootprint", new Vector2(-1.75f, .85f), new Vector2(.95f, .38f));
        Visual(depot, "ForestRoadSign", sign, new Vector2(-6.7f, -2.5f), .8f, .85f).flipX = true;
        SetPoints(depot,
            Point(depot, "WarehouseDoor", new Vector2(2.12f, -.18f), TruthInvestigationController.Action.Door),
            Point(depot, "TransferNotice", new Vector2(4.6f, -.75f), TruthInvestigationController.Action.Notice),
            Point(depot, "BackToClearing", new Vector2(-6.8f, -2.8f), TruthInvestigationController.Action.Back, .65f));
        Save(depot.gameObject.scene);

        outside = EditorSceneManager.OpenScene(Settlement);
        var office = Find<OfficeInfiltrationController>(outside);
        var settlement = Attach(office, TruthInvestigationController.Area.Settlement, new Vector2(-1, -2.7f));
        settlement.office = office;
        Visual(settlement, "Porter_Visual", porter, new Vector2(-4.4f, -1.05f), .82f, .95f);
        Visual(settlement, "RoadsideWoodpile_Visual", logs, new Vector2(-5.1f, -.65f), 1, .56f);
        Visual(settlement, "ForestRoadSign", sign, new Vector2(-7.15f, -.52f), .8f, .85f).flipX = true;
        SetPoints(settlement,
            Point(settlement, "PorterInteraction", new Vector2(-4.4f, -1.52f), TruthInvestigationController.Action.Porter),
            Point(settlement, "ForestPath", new Vector2(-7.15f, -1.05f), TruthInvestigationController.Action.ForestPath));
        Save(outside);

        EditorBuildSettings.scenes = EditorBuildSettings.scenes
            .Concat(new[] { new EditorBuildSettingsScene(Forest, true), new EditorBuildSettingsScene(Warehouse, true) }).ToArray();
        AssetDatabase.SaveAssets();
        EditorSceneManager.OpenScene(previous);
        Debug.Log("[Stage 5] BUILT: 3 areas and 8 interaction points.");
    }

    private static TruthInvestigationController CreateArea(string path, TruthInvestigationController.Area area, Sprite ground, Vector2 spawn)
    {
        var template = EditorSceneManager.OpenScene(Template);
        if (!EditorSceneManager.SaveScene(template, path, true))
            throw new InvalidOperationException("無法建立 " + path);
        var scene = EditorSceneManager.OpenScene(path);
        var office = Find<OfficeInfiltrationController>(scene);
        var stage = Attach(office, area, spawn);
        var ui = Find<CultivationPresentation>(scene);
        ui.sceneChapter = area == TruthInvestigationController.Area.Clearing ? "林邊荒地" : "聚落外緣／糧倉";
        PrefabUtility.RecordPrefabInstancePropertyModifications(ui);
        Object.DestroyImmediate(office.stageWorld);
        Object.DestroyImmediate(office.documentGroup.gameObject);
        Object.DestroyImmediate(office);
        stage.transition.initialScreenState = ChapterEndingController.InitialScreenState.Black;
        var backdrop = Visual(stage, "AgriculturalBackdrop", ground, Vector2.zero, 17.8f, 9.6f, "Background");
        backdrop.sortingOrder = 0;
        Solid(stage.world.transform, "WestBoundary", new Vector2(-7.8f, 0), new Vector2(.35f, 8.5f));
        Solid(stage.world.transform, "EastBoundary", new Vector2(7.8f, 0), new Vector2(.35f, 8.5f));
        Solid(stage.world.transform, "NorthBoundary", new Vector2(0, 4), new Vector2(15.9f, .35f));
        Solid(stage.world.transform, "SouthBoundary", new Vector2(0, -3.9f), new Vector2(15.9f, .35f));
        stage.home.player.transform.position = spawn;
        PrefabUtility.RecordPrefabInstancePropertyModifications(stage.home.player.transform);
        return stage;
    }

    private static TruthInvestigationController Attach(OfficeInfiltrationController office, TruthInvestigationController.Area area, Vector2 spawn)
    {
        var stage = office.gameObject.AddComponent<TruthInvestigationController>();
        stage.area = area;
        stage.home = office.home;
        stage.dialogue = office.dialogue;
        stage.transition = office.transition;
        stage.objective = office.objective;
        stage.endingTitle = office.endingTitle;
        stage.world = new GameObject("TruthInvestigationWorld");
        stage.spawn = Anchor(stage.world.transform, "Stage5Spawn", spawn);
        return stage;
    }

    private static void SetPoints(TruthInvestigationController stage, params NewHomeInteractionPoint[] points)
    {
        stage.points = points;
        if (stage.area != TruthInvestigationController.Area.Settlement)
            stage.home.interactionPoints = points;
        stage.world.SetActive(false);
    }

    private static NewHomeInteractionPoint Point(TruthInvestigationController stage, string name, Vector2 position,
        TruthInvestigationController.Action action, float radius = 1)
    {
        var point = Anchor(stage.world.transform, name, position).gameObject.AddComponent<NewHomeInteractionPoint>();
        point.truthStory = stage;
        point.truthAction = action;
        point.interactionRadius = radius;
        return point;
    }

    private static Sprite Sprite(string path) => AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().First();

    private static SpriteRenderer Visual(TruthInvestigationController stage, string name, Sprite sprite,
        Vector2 position, float width, float height, string layer = "World")
    {
        var root = Anchor(stage.world.transform, name, position);
        var renderer = root.gameObject.AddComponent<SpriteRenderer>();
        renderer.sprite = sprite;
        renderer.sharedMaterial = stage.home.player.GetComponent<SpriteRenderer>().sharedMaterial;
        renderer.sortingLayerName = layer;
        float scale = Mathf.Min(width / sprite.bounds.size.x, height / sprite.bounds.size.y);
        root.localScale = Vector3.one * scale;
        if (layer == "World")
        {
            root.position -= new Vector3(sprite.bounds.center.x, sprite.bounds.min.y) * scale;
            renderer.sortingOrder = -10;
        }
        return renderer;
    }

    private static Transform Anchor(Transform parent, string name, Vector2 position)
    {
        var obj = new GameObject(name);
        obj.transform.SetParent(parent, false);
        obj.transform.position = position;
        return obj.transform;
    }

    private static void Solid(Transform parent, string name, Vector2 position, Vector2 size)
    {
        Anchor(parent, name, position).gameObject.AddComponent<BoxCollider2D>().size = size;
    }

    private static void Save(Scene scene)
    {
        EditorSceneManager.MarkSceneDirty(scene);
        if (!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException("無法保存 " + scene.path);
    }
}
