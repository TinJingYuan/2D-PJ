using System;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;

public static class RationQuestionArtSetup
{
    public const string ArtFolder="Assets/Art/RedDust/Story/";
    [MenuItem("Tools/RedDust/Story/Bind Ration Question Illustrations")]
    public static void Bind()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode)return;
        for(int i=0;i<SceneManager.sceneCount;i++)if(SceneManager.GetSceneAt(i).isDirty){Debug.LogWarning("先儲存場景；未覆寫人工調整。");return;}
        var data=AssetDatabase.LoadAssetAtPath<IllustratedStory>(RationQuestionSetup.DataPath);
        if(data==null||data.pages.Length!=4){Debug.LogError("Existing four-page story missing; no changes.");return;}
        var sprites=new Sprite[4];
        for(int i=0;i<4;i++){
            string path=ArtFolder+$"ParentsRation_{i+1}.png";
            var im=AssetImporter.GetAtPath(path) as TextureImporter;
            if(im==null){Debug.LogError("Missing art: "+path);return;}
            if(!im.userData.Contains("RationArtV1")){
                im.textureType=TextureImporterType.Sprite;im.spriteImportMode=SpriteImportMode.Single;im.spritePixelsPerUnit=100;
                im.mipmapEnabled=false;im.filterMode=FilterMode.Bilinear;im.textureCompression=TextureImporterCompression.Uncompressed;im.maxTextureSize=2048;
                im.userData+="\nRationArtV1";im.SaveAndReimport();
            }
            sprites[i]=AssetDatabase.LoadAssetAtPath<Sprite>(path);if(sprites[i]==null)throw new Exception("Sprite missing "+path);
            if(data.pages[i].illustration!=null&&data.pages[i].illustration!=sprites[i]){Debug.LogWarning("已有人工圖片引用，未覆寫。");return;}
        }
        string[][] lines={
            new[]{"<b>旁白</b>\n這幾週，田裡的工作沒有減少。","<b>旁白</b>\n但每個家庭領到的糧食，卻一天比一天少。"},
            new[]{"<b>父親</b>\n我們每天都在田裡工作，也看見作物收成。","<b>父親</b>\n為什麼配給反而越來越少？","<b>母親</b>\n家裡的孩子已經吃不飽了。","<b>母親</b>\n我們只是想知道原因。"},
            new[]{"<b>組織管理員</b>\n糧食由組織統一分配。","<b>組織管理員</b>\n你們只需要完成工作。","<b>父親</b>\n可是那些糧食究竟送去哪裡了？"},
            new[]{"<b>組織管理員</b>\n聽說你以前是教書的？","<b>組織管理員</b>\n難怪這麼喜歡質問組織。","<b>母親</b>\n我們沒有要反抗，只是希望一家人能活下去。","<b>組織管理員</b>\n你們的意見，我們會記下來。","<b>旁白</b>\n那天，小明第一次發現，連詢問食物的去向，也可能成為一種罪。"}
        };
        for(int i=0;i<4;i++){
            if(data.pages[i].dialogueLines!=null&&data.pages[i].dialogueLines.Length>0&&string.Join("\n",data.pages[i].dialogueLines)!=string.Join("\n",lines[i])){Debug.LogWarning("已有人工逐句文字，未覆寫。");return;}
        }
        for(int i=0;i<4;i++){data.pages[i].illustration=sprites[i];data.pages[i].dialogueLines=lines[i];}
        data.splitIllustrationLayout=true;EditorUtility.SetDirty(data);AssetDatabase.SaveAssets();
        Debug.Log("RATION ART SAVED: four distinct Sprite references, 14 dialogue lines; existing narration, trigger, completion flag and Scene untouched.");
    }
}
