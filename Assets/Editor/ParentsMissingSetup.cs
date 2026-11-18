using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// Explicit, one-shot authoring. Never overwrites an existing installation or dirty Scene.
public static class ParentsMissingSetup
{
    public const string DataPath = "Assets/Story/ParentsMissing.asset";
    static T Find<T>(Scene scene) where T : Component => scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<T>(true)).FirstOrDefault();
    static GameObject Named(Scene scene, string name) => scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<Transform>(true)).FirstOrDefault(t => t.name == name)?.gameObject;
    [MenuItem("Tools/RedDust/Story/Install Parents Missing")]
    public static void Install()
    {
        if (!SceneUiAudit.Safe()) return;
        string previous = SceneManager.GetActiveScene().path;
        var paths = new[] { "New Home", "New Home Interior", "New Home Morning" };
        foreach (var name in paths)
        {
            var check = EditorSceneManager.OpenScene("Assets/Scenes/" + name + ".unity");
            if (Find<ParentsMissingController>(check) != null) { Debug.LogWarning("Stage 3 already configured; preserving all saved edits. No changes."); EditorSceneManager.OpenScene(previous); return; }
        }
        var reference = EditorSceneManager.OpenScene("Assets/Scenes/New Home Assembly.unity");
        var layout = Find<LaborDayLayout>(reference);
        var citizens = layout.crowdSprites.Where(s => s != null).ToArray();
        var guard = layout.soldierSprite;
        if (citizens.Length < 2 || guard == null) throw new Exception("Existing character art missing; no substitutes generated.");
        var data = AssetDatabase.LoadAssetAtPath<ParentsMissingStory>(DataPath);
        if (data == null) { data = ScriptableObject.CreateInstance<ParentsMissingStory>(); Fill(data); AssetDatabase.CreateAsset(data, DataPath); }
        foreach (var name in paths)
        {
            var scene = EditorSceneManager.OpenScene("Assets/Scenes/" + name + ".unity");
            var home = Find<NewHomeSceneController>(scene); var labor = Find<LaborDayController>(scene);
            var host = home != null ? home.gameObject : labor.gameObject;
            var c = host.AddComponent<ParentsMissingController>(); c.story = data; c.home = home;
            c.transition = home != null ? home.travel.transition : labor.transition;
            c.objective = home != null ? Find<NewHomeQuestController>(scene).questText : labor.objective;
            c.interior = name == "New Home Interior";
            if (home != null)
            {
                c.oldQuest = Find<NewHomeQuestController>(scene); c.oldEvening = Find<NewHomeEveningController>(scene);
                c.family = Named(scene, "FamilyInteractionPoints");
                // Existing main UI, not the separate arrival illustration UI.
                c.dialogue = host.GetComponents<DialogueTextController>().First(d => new SerializedObject(d).FindProperty("nameText").objectReferenceValue != null);
                if (c.interior)
                {
                    Bind(Named(scene, "SleepingMatInteraction").GetComponent<NewHomeInteractionPoint>(), c, ParentsMissingController.Action.Bed);
                    Bind(Named(scene, "ExitToNewHome").GetComponent<NewHomeInteractionPoint>(), c, ParentsMissingController.Action.Door);
                    c.interiorMusic = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<AudioSource>(true)).Where(a => a.loop && a.clip != null).ToArray();
                }
                else
                {
                    var root = new GameObject("ParentsMissingResidents"); c.residents = root;
                    // Ground anchors; all fixed visuals/colliders saved below these points.
                    var a = Person(root.transform, "FrightenedNeighbor", new Vector2(-4.5f, -.6f), citizens[0], c, ParentsMissingController.Action.Neighbor);
                    var b = Person(root.transform, "WitnessResident", new Vector2(1.1f, -.15f), citizens[1], c, ParentsMissingController.Action.Witness);
                    var m = Person(root.transform, "OrganizationManager", new Vector2(5.25f, 1.1f), guard, c, ParentsMissingController.Action.Manager);
                    home.interactionPoints = home.interactionPoints.Concat(new[] { a, b, m }).ToArray();
                    EditorUtility.SetDirty(home);
                }
            }
            else { c.dialogue = labor.dialogue; labor.parentsMissing = c; EditorUtility.SetDirty(labor); }
            EditorUtility.SetDirty(c); EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene);
        }
        AssetDatabase.SaveAssets(); EditorSceneManager.OpenScene(previous);
        File.WriteAllText("/private/tmp/reddust-stage3/setup.txt", "SAVED: ParentsMissing.asset; New Home, New Home Interior, New Home Morning. Existing points and UI reused; 3 fixed NPCs, colliders and WorldYSort authored.\n");
        Debug.Log("PARENTS MISSING: authored three Scenes and shared dialogue data. Re-running installer preserves existing configuration.");
    }
    static void Bind(NewHomeInteractionPoint p, ParentsMissingController c, ParentsMissingController.Action action)
    { p.missingStory = c; p.missingAction = action; EditorUtility.SetDirty(p); }
    static NewHomeInteractionPoint Person(Transform parent, string name, Vector2 position, Sprite sprite, ParentsMissingController c, ParentsMissingController.Action action)
    {
        var go = new GameObject(name); go.transform.SetParent(parent, false); go.transform.position = position;
        var p = go.AddComponent<NewHomeInteractionPoint>(); p.interactionRadius = 1.15f; Bind(p, c, action);
        var art = new GameObject("Visual", typeof(SpriteRenderer), typeof(BoxCollider2D), typeof(WorldYSort)); art.transform.SetParent(go.transform, false);
        var sr = art.GetComponent<SpriteRenderer>(); sr.sprite = sprite;
        float height = .95f, scale = height / sprite.bounds.size.y;
        art.transform.localScale = Vector3.one * scale;
        art.transform.localPosition = new Vector3(-sprite.bounds.center.x * scale, -sprite.bounds.min.y * scale, 0);
        var solid = art.GetComponent<BoxCollider2D>(); solid.isTrigger = false;
        solid.size = new Vector2(sprite.bounds.size.x * .62f, sprite.bounds.size.y * .16f);
        solid.offset = new Vector2(sprite.bounds.center.x, sprite.bounds.min.y + solid.size.y / 2);
        var sort = art.GetComponent<WorldYSort>(); sort.groundAnchor = go.transform; sort.Apply();
        return p;
    }
    static DialogueTextController.DialogueLine[] Lines(params string[] entries) => entries.Select(s => { int i = s.IndexOf('|'); return new DialogueTextController.DialogueLine { speakerName = s.Substring(0, i), content = s.Substring(i + 1) }; }).ToArray();
    static void Fill(ParentsMissingStory d)
    {
        d.handoff = Lines("旁白|隔天傍晚，我被派去搬運農具。", "旁白|等我回到家時，天已經快黑了。");
        d.homeIntro = Lines("小明|……爸？", "小明|媽？", "小明|怎麼都不在？");
        d.bed = Lines("小明|被褥都還在。", "小明|如果他們要去別的地方，應該會帶上這些東西才對。", "小明|而且……他們從來不會一聲不響地把我留在這裡。");
        d.door = Lines("小明|門沒有鎖。", "小明|也沒有留下任何口信。", "小明|難道他們出了什麼事？");
        d.leaveHome = Lines("小明|一直待在這裡也沒有用。", "小明|也許附近的人看見了什麼。");
        d.neighbor = Lines("小明|請問……你有看到我爸媽嗎？", "鄰居|你父母？", "鄰居|我……我不知道。", "小明|他們不見了，家裡也沒留下任何消息。", "鄰居|孩子，有些事情還是不要問太多。", "鄰居|你去問問住在路口的那個人吧。", "鄰居|我不能再說了。", "小明|……好，謝謝你。");
        d.witness = Lines("小明|有人說你可能看見我爸媽。", "小明|拜託你告訴我，他們去哪裡了？", "目擊者|……我確實看見了。", "目擊者|今天下午，有幾個穿著組織制服的人來到你家。", "小明|他們來做什麼？", "目擊者|我看見你父親和母親被他們帶走。", "目擊者|兩個人是一起離開的。", "小明|他們有說要去哪裡嗎？", "目擊者|沒有。", "目擊者|你父親似乎想問些什麼，但那些人沒有讓他繼續說。", "目擊者|我不敢靠近。", "小明|所以……他們是被組織帶走的？", "目擊者|我只能告訴你我親眼看見的事。", "目擊者|其他的，我真的不知道。", "小明|……我明白了。", "小明|謝謝你願意告訴我。");
        d.manager = Lines("小明|我想知道我父母去哪裡了。", "管理員|名字？", "小明|我父親以前是老師。昨天他和我母親曾經來問過糧食配給的事情。", "管理員|……是那兩個人。", "管理員|他們已經被調往其他工作地點。", "小明|調走了？", "小明|可是為什麼沒有人通知我？", "管理員|這是組織的安排，不需要向每個家庭解釋。", "小明|那我可以知道他們被調去哪裡嗎？", "管理員|我不知道。", "管理員|回去做好你自己的工作。", "管理員|不要再問了。");
        d.doubt = Lines("小明|如果只是調去別的地方……", "小明|為什麼連去了哪裡都不能告訴我？", "小明|而且他們什麼東西都沒有帶走。");
        d.records = Lines("小明|管理員說，我爸媽被調到其他地方工作了。", "目擊者|調走？", "目擊者|可是……正常的工作調動應該會有登記。", "目擊者|管理所會留下人員調動紀錄。", "小明|所以只要找到紀錄，就能知道他們去了哪裡？", "目擊者|照理說是這樣。", "目擊者|但你千萬要小心。", "目擊者|那些紀錄不是普通居民可以隨便看的。", "小明|……我知道了。", "小明|我一定要查清楚。");
        d.ending = Lines("旁白|組織說父母被調走了。", "旁白|但沒有通知、沒有目的地，也沒有留下任何訊息。", "旁白|如果管理所真的保存著調動紀錄……", "旁白|那裡也許藏著答案。");
        d.waitForInvestigation = Lines("居民|你先回家看看，有沒有留下什麼消息。");
        d.waitForNeighbor = Lines("居民|你是在找人嗎？先問問住處左側的鄰居吧。");
        d.managerWaiting = Lines("管理員|沒事就回去，不要在這裡逗留。");
    }
}
