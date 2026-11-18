using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Stage = WarehouseRevoltController;
using Object = UnityEngine.Object;

public static class WarehouseRevoltUpgrade
{
    const string Yard = "Assets/Scenes/GrainWarehouseExterior.unity";
    const string Storage = "Assets/Scenes/GrainWarehouseInterior.unity";
    const string Art = "Assets/Art/RedDust/Stage6/";
    static readonly string[] Names = {
        "GrainTransportPreparation", "WarehouseDoorOpened", "HiddenGrainRevealed",
        "VillagersWitnessGrain", "AdministratorConfrontation", "GuardsHesitation",
        "TransportBlocked", "SettlementAfterUprising", "FirstSuppression", "PortersRefuse", "GuardsSplit"
    };
    static readonly int[] ArtOrder = { 0, 1, 2, 3, 4, 5, 8, 9, 10, 6, 7 };

    [MenuItem("Tools/RedDust/Story/Configure final warehouse events")]
    public static void Build()
    {
        if (!SceneUiAudit.Safe() || SceneManager.sceneCount != 1) return;
        string previous = SceneManager.GetActiveScene().path;
        if (string.IsNullOrEmpty(previous)) return;
        try
        {
            var yard = EditorSceneManager.OpenScene(Yard);
            var stage = Find<Stage>(yard);
            var storage = EditorSceneManager.OpenPreviewScene(Storage);
            bool configured;
            try { configured = Find<Stage>(storage).storyPlayer != null; }
            finally { EditorSceneManager.ClosePreviewScene(storage); }

            bool hasPoints = stage.points.Any(p => p.warehouseAction == Stage.Action.Preparation);
            if (hasPoints || configured)
            {
                if (!hasPoints || !configured)
                    throw new InvalidOperationException("部分場景已有結局配置，保留原有編輯。");
                return;
            }

            var asset = stage.uprising;
            var old = asset.pages;
            var fallback = new[] {
                SpriteAt("Assets/Art/RedDust/Stage5/GrainWarehouse_Exterior.png"),
                SpriteAt(Art + "TEMP_OpenWarehouse.png"),
                SpriteAt("Assets/Art/RedDust/Office/OfficeInterior.png"),
                old[0].illustration, old[1].illustration, old[2].illustration,
                SpriteAt("Assets/Art/RedDust/Story/ParentsRation_1.png"), old[3].illustration
            };
            string[][] lines = {
                new[] { "隔日清晨。守衛正在點貨，搬運工把第一批箱子擺到路邊。", "小明：就是今天……如果糧食被運走，就再也找不到證據了。" },
                new[] { "趁守衛轉身清點貨物，小明把空木箱推進門板和牆之間。", "門板抵住木箱。從敞開的門口，已經能看見一排排麻袋。" },
                new[] { "小明：原來……糧食一直都在這裡。", "小明：大家每天都在挨餓……他們卻把這麼多糧食藏在這裡。", "後進來的搬運工也停住了腳步。有人把消息帶出了倉門。" },
                new[] { "居民循著騷動走到門口。年長的婦人俯身，摸到袋口露出的米。", "居民：我們排了半天，才拿到一小碗。這裡怎麼會有這麼多？" },
                new[] { "管理員：誰允許你們擅自靠近？這些是統一保管的應急物資！立刻回到工作崗位！", "有人後退半步。有人低聲問：萬一真是要留給聚落用的呢？", "小明把從管理所查到的轉運線索和今早清單攤開：如果這些米是留給大家的，為什麼還要秘密運到別的地方？", "搬運工：我的名字在第一趟交接名單上。他們交代的是送出聚落，沒說要留給任何一戶。" },
                new[] { "一名居民要求公開分配簿。另一個人拉住她的袖口，提醒她守衛還握著槍。", "管理員：把門關上！沒有命令，誰都不准靠近！", "搬運工站在箱子旁，沒有去拉門。兩名居民走到他身邊。", "一名守衛仍守著貨車，另一名把槍口垂向地面，沒有上前驅散人群。" },
                new[] { "到了近午，管理員仍催促第一車離開。搬運工把手從車把上放下。", "有人還怕得不敢出聲，但已經有居民站進路中央，要求先停運、清點，再公開糧食分配。", "奉命看車的守衛等不到人裝貨。車沒有開動，管理員帶著仍跟隨他的人退回路口。" },
                new[] { "傍晚，糧食仍在倉裡。居民輪班看守，也開始按戶記錄誰還缺米。", "幾天後，這個聚落的哨口沒再有人值守。沒有人知道其他地方會怎樣。", "小明想起管理所裡那臺收音機，決定去聽聽外面的消息。" }
            };
            asset.pages = lines.Select((l, i) => new IllustratedStory.Page {
                dialogueLines = l, illustration = fallback[i]
            }).ToArray();
            EditorUtility.SetDirty(asset);

            var root = stage.stageWorld.transform;
            var crate = SpriteAt(Art + "TEMP_WoodCrate.png");
            stage.looseCrate = Visual(root, stage, "LooseDoorCrate", crate, new Vector2(2.95f, -.16f), .53f, new Vector2(.35f, .25f)).gameObject;
            stage.doorStop = Visual(root, stage, "BracedDoorCrate", crate, new Vector2(2.63f, .13f), .53f, new Vector2(.35f, .25f)).gameObject;
            stage.doorStop.SetActive(false);
            stage.loadingCrew = Child(root, "DawnLoadingCrew", Vector2.zero).gameObject;
            var crew = stage.loadingCrew.transform;
            var guardSprite = AssetDatabase.LoadAllAssetsAtPath("Assets/Art/RedDust/Soldier_Idle_Sheet.png")
                .OfType<Sprite>().First(s => s.name == "Soldier_Idle_01");
            var animator = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>("Assets/Animation/Soldier_Animator.controller");
            foreach (var pos in new[] { new Vector2(-.9f, -.05f), new Vector2(3.6f, -.55f) })
            {
                var guard = Visual(crew, stage, "LoadingGuard", guardSprite, pos, .52f, new Vector2(.33f, .22f));
                guard.GetComponentInChildren<SpriteRenderer>().gameObject.AddComponent<Animator>().runtimeAnimatorController = animator;
            }
            Visual(crew, stage, "LoadingSacks", SpriteAt(Art + "TEMP_GrainSacks.png"), new Vector2(-2.45f, -.35f), 1.0f, new Vector2(.68f, .28f));
            stage.points = stage.points.Concat(new[] {
                Point(stage, Stage.Action.Preparation, new Vector2(-4.25f, -.9f)),
                Point(stage, Stage.Action.WaitForLoading, new Vector2(-3.45f, -.72f)),
                Point(stage, Stage.Action.BraceDoor, new Vector2(2.12f, -.25f))
            }).ToArray();
            Save(yard);

            var room = EditorSceneManager.OpenScene(Storage);
            var inside = Find<Stage>(room);
            var sourceScene = EditorSceneManager.OpenScene(Yard, OpenSceneMode.Additive);
            try
            {
                var source = Find<Stage>(sourceScene).storyPlayer;
                var copy = Object.Instantiate(source.gameObject);
                SceneManager.MoveGameObjectToScene(copy, room);
                copy.name = "HiddenGrainIllustratedCanvas";
                inside.storyPlayer = copy.GetComponent<IllustratedStoryPlayer>();
                inside.storyPlayer.player = inside.home.player;
                inside.uprising = asset;
            }
            finally { EditorSceneManager.CloseScene(sourceScene, true); }
            Save(room);
            AssetDatabase.SaveAssets();
            Debug.Log("[Warehouse Final] Rebuilt dawn, crate and witness flow in two saved scenes.");
        }
        finally { EditorSceneManager.OpenScene(previous); }
    }

    [MenuItem("Tools/RedDust/Story/Bind final warehouse illustrations")]
    public static void BindArt()
    {
        var story = AssetDatabase.LoadAssetAtPath<IllustratedStory>("Assets/Story/WarehouseRevolt.asset");
        if (story == null || story.pages.Length != Names.Length)
            throw new InvalidOperationException("Eleven authored story pages are required.");
        int bound = 0;
        for (int i = 0; i < Names.Length; i++)
        {
            string path = Art + $"Final_{i + 1:00}_{Names[i]}.png";
            if (!File.Exists(path)) continue;
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            if (importer == null) throw new InvalidOperationException("Missing importer: " + path);
            if (importer.textureType != TextureImporterType.Sprite)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.mipmapEnabled = false;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.SaveAndReimport();
            }
            int page = Array.IndexOf(ArtOrder, i);
            story.pages[page].illustration = SpriteAt(path);
            bound++;
        }
        EditorUtility.SetDirty(story);
        AssetDatabase.SaveAssets();
        Debug.Log($"[Warehouse Final] Bound {bound}/{Names.Length} final illustrations.");
    }

    static Transform Child(Transform parent, string name, Vector2 pos)
    {
        var obj = new GameObject(name);
        obj.transform.SetParent(parent, false);
        obj.transform.position = pos;
        return obj.transform;
    }

    static NewHomeInteractionPoint Point(Stage stage, Stage.Action action, Vector2 pos)
    {
        var p = Child(stage.stageWorld.transform, action + "Interaction", pos).gameObject.AddComponent<NewHomeInteractionPoint>();
        p.warehouseStory = stage;
        p.warehouseAction = action;
        p.interactionRadius = .95f;
        return p;
    }

    static Transform Visual(Transform parent, Stage stage, string name, Sprite sprite, Vector2 position, float width, Vector2 footprint)
    {
        var root = Child(parent, name, position);
        var art = Child(root, name + "_Art", position);
        var renderer = art.gameObject.AddComponent<SpriteRenderer>();
        renderer.sprite = sprite;
        renderer.sharedMaterial = stage.home.player.GetComponent<SpriteRenderer>().sharedMaterial;
        float scale = width / sprite.bounds.size.x;
        art.localScale = Vector3.one * scale;
        art.position -= new Vector3(sprite.bounds.center.x, sprite.bounds.min.y, 0) * scale;
        var sort = art.gameObject.AddComponent<WorldYSort>();
        sort.groundAnchor = root;
        sort.Apply();
        root.gameObject.AddComponent<BoxCollider2D>().size = footprint;
        return root;
    }

    static Sprite SpriteAt(string path) => AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().First();
    static T Find<T>(Scene scene) where T : Component =>
        scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<T>(true)).First();
    static void Save(Scene scene)
    {
        EditorSceneManager.MarkSceneDirty(scene);
        if (!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException(scene.path);
    }
}
