using TMPro;
using UnityEngine;

// Preview geometry is temporary; sprites and dimensions can be replaced independently of the quest.
[ExecuteAlways]
public class LaborDayLayout : MonoBehaviour
{
    public bool bakedField;
    [SerializeField] private GameObject savedSettlement;
    public int area; // 0 interior, 1 settlement, 2 field
    public Sprite soldierSprite, manSprite, womanSprite;
    public TMP_FontAsset font;
    public Sprite[] crowdSprites;
    public Sprite farmPlotSprite, sproutSprite, directionSignSprite;
    private GameObject generated, crowd, team;
    private readonly GameObject[] weeds = new GameObject[3];
    private Sprite square;
    public static readonly Vector2 AssemblyPoint = new Vector2(1, -2.5f);
    public static readonly Vector2 TeamPoint = new Vector2(6, -1);
    public static readonly Vector2 HomePoint = new Vector2(-2, .5f);
    public static readonly Vector2 ForemanPoint = new Vector2(-5, 1);
    public static readonly Vector2 RationPoint = new Vector2(-5, -2);
    public static readonly Vector2 ExitPoint = new Vector2(-7, -2);
    public static readonly Vector2[] WorkPoints = { new Vector2(-1, 0), new Vector2(1, 0), new Vector2(3, 0) };
    private void OnEnable()
    {
        if (area == 1 && savedSettlement != null)
        {
            BindSavedSettlement();
            return;
        }
        if (bakedField && area == 2) return;
        if (generated != null) return;
        generated = new GameObject("LaborDayPreview") { hideFlags = HideFlags.DontSave };
        generated.transform.SetParent(transform, false);
        square = Sprite.Create(Texture2D.whiteTexture, new Rect(0,0,Texture2D.whiteTexture.width,Texture2D.whiteTexture.height), Vector2.one * .5f, Texture2D.whiteTexture.width);
        square.hideFlags = HideFlags.DontSave;
        if (area == 1) BuildSettlement();
        if (area == 2) { BuildField(); PolishField(); }
        if (area != 0)
        {
            Wall("NorthBoundary",0,4.7f,18,.3f); Wall("SouthBoundary",0,-4.7f,18,.3f);
            Wall("WestBoundary",-8.7f,0,.3f,9.5f); Wall("EastBoundary",8.7f,0,.3f,9.5f);
        }
    }
    private void BindSavedSettlement()
    {
        generated = savedSettlement;
        crowd = generated.transform.Find("集合民眾").gameObject;
        team = generated.transform.Find("分組後的工作隊伍").gameObject;
        RefreshProgress();
    }

    private void BuildSettlement()
    {
        Label("集合廣場", new Vector2(2, 3.4f));
        Person("宣布工作的幹部", new Vector2(2, 2.2f), soldierSprite);
        Person("左側士兵", new Vector2(-.5f, 1.2f), soldierSprite);
        Person("右側士兵", new Vector2(4.5f, 1.2f), soldierSprite);
        crowd = Group("集合民眾");
        for (int row = 0; row < 3; row++)
            for (int col = 0; col < 4; col++)
                Civilian("居民", new Vector2(.2f + col * 1.05f, .7f - row * .85f), row * 4 + col, crowd.transform);
        team = Group("分組後的工作隊伍");
        for (int i = 0; i < 3; i++) Civilian("工作組居民", new Vector2(5.2f + i * .7f, .4f), i + 3, team.transform);
        Label("通往耕作區 →", new Vector2(6, 1.5f));
        Part("集合站位", AssemblyPoint, new Vector2(.8f,.3f), new Color(.75f,.66f,.39f), -1);
        team.SetActive(false);
        if (directionSignSprite != null) { generated.transform.Find("集合站位").GetComponent<SpriteRenderer>().enabled = false; Sign("通往耕作區 →", false); }
        RefreshProgress();
    }
    private void BuildField()
    {
        Part("耕作地", new Vector2(1,1), new Vector2(10,6), new Color(.34f,.25f,.14f), -3);
        for (int i = 0; i < 8; i++) Part("田埂",new Vector2(-3.5f+i*1.25f,1),new Vector2(.07f,6),new Color(.22f,.17f,.1f),-2);
        Person("帶隊居民", ForemanPoint + Vector2.up * .7f, manSprite);
        Person("監督士兵", new Vector2(6,2.6f), soldierSprite);
        for (int i = 0; i < 3; i++) Person("工作的居民", new Vector2(-1+i*2,2.5f), i%2==0?manSprite:womanSprite);
        Label("帶隊居民", new Vector2(-5,2.7f));
        Label("← 返回聚落", new Vector2(-6.8f,-3));
        Label("配給桌", new Vector2(-5,-.9f));
        Part("配給桌",RationPoint,new Vector2(1.5f,.5f),new Color(.47f,.32f,.18f),0);
        for (int i = 0; i < 3; i++)
        {
            weeds[i] = Group("待清理雜草_"+(i+1));
            for(int j=0;j<7;j++)
            {
                var blade = Part("雜草",WorkPoints[i]+new Vector2((j-3)*.12f,(j%3)*.12f),new Vector2(.08f,.6f),new Color(.29f,.39f,.16f),1);
                blade.transform.SetParent(weeds[i].transform,true);
                blade.transform.rotation = Quaternion.Euler(0,0,(j-3)*9);
            }
        }
    }
    private void PolishField()
    {
        if (farmPlotSprite != null)
        {
            var ground = generated.transform.Find("耕作地");
            ground.GetComponent<SpriteRenderer>().enabled = false;
            Visual(ground, farmPlotSprite, 10f, -3);
            foreach (Transform child in generated.transform)
                if (child.name == "田埂") child.GetComponent<SpriteRenderer>().enabled = false;
        }
        if (sproutSprite != null)
            for (int i=0;i<weeds.Length;i++)
            {
                foreach (var old in weeds[i].GetComponentsInChildren<SpriteRenderer>()) old.enabled=false;
                var visual = Visual(weeds[i].transform, sproutSprite, .85f, 1);
                visual.transform.position = WorkPoints[i];
            }
        if (directionSignSprite != null) Sign("← 返回聚落", true);
        if (crowdSprites != null && crowdSprites.Length > 0)
        {
            int i=0;
            foreach (Transform child in generated.transform)
                if (child.name == "帶隊居民" || child.name == "工作的居民")
                {
                    var old=child.GetComponent<SpriteRenderer>();
                    if(old==null)continue;
                    var sprite=crowdSprites[(i++)%crowdSprites.Length];
                    if(sprite==null)continue;
                    old.enabled=false;
                    var visual=Visual(child,sprite,1.15f*sprite.bounds.size.x/sprite.bounds.size.y,4);
                    visual.transform.position=child.position+Vector3.down*.575f;
                }
        }
    }
    private GameObject Visual(Transform parent, Sprite sprite, float width, int order)
    {
        var go=Group(sprite.name+"_Art");
        go.transform.position=parent.position;
        go.transform.localScale=Vector3.one*(width/Mathf.Max(.01f,sprite.bounds.size.x));
        var sr=go.AddComponent<SpriteRenderer>();sr.sprite=sprite;sr.sortingOrder=order;
        go.transform.SetParent(parent,true);
        return go;
    }
    private void Sign(string label, bool left)
    {
        var original=generated.transform.Find(label);
        if(original==null)return;
        var text=original.GetComponent<TextMeshPro>();
        text.text=left?"返回聚落":"耕作區";
        text.fontSize=1.25f;
        var go=Visual(original,directionSignSprite,1.35f,0);
        // Keep navigation artwork anchored to the same coordinates used by the F interaction.
        Vector2 interaction = left ? ExitPoint : TeamPoint;
        original.position = interaction + Vector2.up * .65f;
        go.transform.position = interaction + Vector2.up * .35f;
        go.GetComponent<SpriteRenderer>().flipX=left;
    }
    public void RefreshProgress()
    {
        // Ration is granted before the existing return-to-settlement route is available.
        // Restore the evening arrangement immediately when this scene is recreated.
        bool returningFromWork = LaborDayProgress.Ration;
        if (crowd != null) crowd.SetActive(!LaborDayProgress.Assembled && !returningFromWork);
        if (team != null) team.SetActive(LaborDayProgress.Assembled && !returningFromWork);
        if (area == 1 && generated != null)
        {
            var officer = generated.transform.Find("宣布工作的幹部");
            if (officer != null) officer.gameObject.SetActive(!returningFromWork);
            var leftGuard = generated.transform.Find("左側士兵");
            var rightGuard = generated.transform.Find("右側士兵");
            // Keep a clear passage through TeamPoint; reuse the existing two guards.
            if (leftGuard != null) leftGuard.localPosition = returningFromWork
                ? TeamPoint + new Vector2(-1f, .7f) : new Vector2(-.5f, 1.2f);
            if (rightGuard != null) rightGuard.localPosition = returningFromWork
                ? TeamPoint + new Vector2(1f, .7f) : new Vector2(4.5f, 1.2f);
        }
        for (int i=0;i<weeds.Length;i++) if (weeds[i]!=null) weeds[i].SetActive(!LaborDayProgress.Cleared[i]);
    }
    private GameObject Group(string name)
    {
        var go = new GameObject(name) { hideFlags = HideFlags.DontSave };
        go.transform.SetParent(generated.transform,false); return go;
    }
    private GameObject Part(string name,Vector2 position,Vector2 size,Color color,int order)
    {
        var go=Group(name); go.transform.localPosition=position; go.transform.localScale=new Vector3(size.x,size.y,1);
        var sr=go.AddComponent<SpriteRenderer>();sr.sprite=square;sr.color=color;sr.sortingOrder=order;return go;
    }
    private void Civilian(string name, Vector2 position, int index, Transform parent)
    {
        if (crowdSprites == null || crowdSprites.Length == 0)
        {
            Person(name, position, index % 2 == 0 ? manSprite : womanSprite, parent);
            return;
        }
        var sprite = crowdSprites[index % crowdSprites.Length];
        if (sprite == null) return;
        var go = Group(name + "_" + (index % crowdSprites.Length + 1));
        // Foot-aligned pivots keep every figure on the same row despite different crops.
        go.transform.localPosition = position + Vector2.down * .575f;
        go.transform.localScale = Vector3.one * (1.15f / Mathf.Max(.01f, sprite.bounds.size.y));
        var renderer = go.AddComponent<SpriteRenderer>();
        renderer.sprite = sprite;
        renderer.sortingOrder = 20 - Mathf.RoundToInt(position.y * 10);
        go.transform.SetParent(parent, true);
    }
    private void Person(string name,Vector2 pos,Sprite sprite,Transform parent=null)
    {
        if(sprite==null)return;
        var go=Group(name);go.transform.localPosition=pos;
        go.transform.localScale=Vector3.one*(1.15f/Mathf.Max(.01f,sprite.bounds.size.y));
        var sr=go.AddComponent<SpriteRenderer>();sr.sprite=sprite;sr.sortingOrder=4;
        if(parent!=null)go.transform.SetParent(parent,true);
    }
    private void Label(string value,Vector2 pos)
    {
        var go=Group(value);go.transform.localPosition=pos;
        var text=go.AddComponent<TextMeshPro>();text.font=font;text.text=value;text.fontSize=2.5f;
        text.alignment=TextAlignmentOptions.Center;text.rectTransform.sizeDelta=new Vector2(4,.7f);
        text.GetComponent<MeshRenderer>().sortingOrder=10;
    }
    private void Wall(string name,float x,float y,float w,float h)
    {
        var go=Group(name);go.transform.localPosition=new Vector2(x,y);go.AddComponent<BoxCollider2D>().size=new Vector2(w,h);
    }
    private void OnDisable()
    {
        if (generated != savedSettlement)
        {
            if (Application.isPlaying) Destroy(generated);
            else DestroyImmediate(generated);
        }
        if (Application.isPlaying) Destroy(square);
        else DestroyImmediate(square);
        generated=null;square=null;
    }
}
