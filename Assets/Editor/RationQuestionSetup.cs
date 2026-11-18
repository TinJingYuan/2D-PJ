using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class RationQuestionSetup
{
    public const string DataPath="Assets/Story/ParentsRationQuestion.asset";
    [MenuItem("Tools/RedDust/Story/Install Parents Ration Question")]
    public static void Install()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode)return;
        for(int i=0;i<SceneManager.sceneCount;i++)if(SceneManager.GetSceneAt(i).isDirty){Debug.LogWarning("請先儲存場景；未覆寫人工調整。");return;}
        var scene=EditorSceneManager.OpenScene(WeeksLaterStorySetup.ScenePath);
        var c=Object.FindAnyObjectByType<LaborDayController>();
        if(c==null||c.area!=0||c.illustratedStory==null||c.weeksLaterStory==null){Debug.LogError("既有數週後圖文配置不完整，未修改。");return;}
        var data=AssetDatabase.LoadAssetAtPath<IllustratedStory>(DataPath);
        if(data==null){
            data=ScriptableObject.CreateInstance<IllustratedStory>();data.storyId="PARENTS_RATION_QUESTION";
            string[] text={
                "<b>越來越少的配給</b>\n\n<b>旁白</b>\n這幾週，田裡的工作沒有減少。\n但每個家庭領到的糧食，卻一天比一天少。",
                "<b>父母提出疑問</b>\n\n<b>父親</b>\n我們每天都在田裡工作，也看見作物收成。\n為什麼配給反而越來越少？\n<b>母親</b>\n家裡的孩子已經吃不飽了。\n我們只是想知道原因。",
                "<b>組織拒絕回答</b>\n\n<b>組織人員</b>\n糧食由組織統一分配。\n你們只需要完成工作。\n<b>父親</b>\n可是那些糧食究竟送去哪裡了？",
                "<b>危險的質問</b>\n\n<b>組織人員</b>\n聽說你以前是教書的？\n難怪這麼喜歡質問組織。\n<b>母親</b>\n我們沒有要反抗，只是希望一家人能活下去。\n<b>組織人員</b>\n你們的意見，我們會記下來。\n<b>旁白</b>\n那天，小明第一次發現，連詢問食物的去向，也可能成為一種罪。"};
            data.pages=new IllustratedStory.Page[text.Length];for(int i=0;i<text.Length;i++)data.pages[i]=new IllustratedStory.Page{narration=text[i]};
            AssetDatabase.CreateAsset(data,DataPath);
        }
        if(c.rationQuestionStory!=null){Debug.Log("Existing ration story preserved.");return;}
        c.rationQuestionStory=data;EditorUtility.SetDirty(c);EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();
        Debug.Log("RATION QUESTION SAVED: Morning -> existing WeeksLaterHome -> ParentsRationQuestion, fixed UI reused; no world objects added.");
    }
}
