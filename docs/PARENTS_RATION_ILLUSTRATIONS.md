# 父母質疑糧食配給：正式插畫修正

2026-10-27。本輪修正既有事件的呈現，不增加後續劇情。所有檔案路徑相對 Unity 專案根目錄。

## 四張正式資產

均為內建 imagegen 產生的原創插畫，1672×941（接近16:9）；以既有 WeeksLater_3、先生成的配給畫面作為人物／畫風參考，後續使用同一組父母與管理員身份及服裝參考。四個 PNG 雜湊不同，沒有以同圖冒充四頁，圖片沒有中文字／對話框／UI。

1. `Assets/Art/RedDust/Story/ParentsRation_1.png`：居民排隊、碗中少量糧食。
2. `Assets/Art/RedDust/Story/ParentsRation_2.png`：父母向管理員提出疑問。
3. `Assets/Art/RedDust/Story/ParentsRation_3.png`：管理員以手勢冷漠拒答。
4. `Assets/Art/RedDust/Story/ParentsRation_4.png`：管理員質問父親，母親緊張扶著父親。

Sprite Single、PPU100、Bilinear、無壓縮、Max2048、Mipmap關閉。Image保持比例；完整插畫置於上方70%區域，左右留邊以避免拉伸或裁人物，下方30%為原有風格文字面板。沿用原固定Canvas／Image／TMP字型、字級及面板顏色，沒有新增另一套介面。

## 圖文同步

`ParentsRationQuestion.asset` 四頁分別引用四個 Sprite；每頁新增可編輯 `dialogueLines`，句數為2／4／3／5，共14句，保留原完整 narration 作為舊格式資料。

`IllustratedStoryPlayer.NextLine` 只換文字，不換圖也不淡出圖片。讀完當頁最後一句，再按F才經NextPage淡出／換圖／淡入。提示顯示目前句數；開場與長按F需放開後再按，不連跳。沒有逐句資料的舊故事繼續使用原 narration；原 WeeksLaterHome 三頁未啟用新 splitIllustrationLayout，版面不變。

原觸發仍是勞動日返家休息→數週後三頁→本四頁。原LaborDayController與LaborDayProgress本輪未修改，完成旗標仍是PARENTS_RATION_QUESTION_DONE。播放鎖定世界互動、完成恢復控制的既有流程保留。重載保存到頁碼，因此會從該頁第一句續讀；不是逐句存檔。原啟動流程清除GameFlag的政策也未改。

## 本輪檔案清單

修改：
- `Assets/CS/IllustratedStory.cs`：可選逐句資料及分區版面開關。
- `Assets/CS/IllustratedStoryPlayer.cs`：同圖逐句閱讀、該事件70/30布局，結束還原布局。
- `Assets/Story/ParentsRationQuestion.asset`：四張圖片、14句與版面開關。
- `Assets/Editor/RationQuestionValidation.cs`：對應逐句邏輯的局部模擬、Game View擷取、兩解析度UI檢查。
- `docs/UNITY_PROJECT_MAP.md`、`docs/PARENTS_RATION_QUESTION.md`：受影響索引與舊說明。

新增：
- 四張上述PNG及各自Unity產生的.meta。
- `Assets/Editor/RationQuestionArtSetup.cs`及.meta：只綁既有資料資產，已有人工圖片／逐句資料、髒場景時保護，不重跑關卡初始化。
- 本文件、`docs/RATION_ART_PROMPTS.md`、`docs/ration-art-review/`驗收畫面與紀錄。

**本輪不需要修改Scene或Prefab**：Morning已有固定IllustratedStoryCanvas及原資產引用，直接更新同GUID資產與既有播放器。沒有新增場景物件、改任務、NPC或出入口。

## 驗收分類

**靜態查證**：四PNG尺寸、不同雜湊、Sprite Import、meta GUID及四頁引用吻合；原故事資產GUID保留；同圖逐句/頁末換圖邏輯核對。

**Play Mode局部模擬**：從原數週後第三頁銜接新四頁，檢查四個Image實際Sprite、enabled及透明度、保持比例、圖片與文字區不重疊；14句對應同圖、長按F、移動/互動鎖、重複Play拒絕、第二頁重載續讀、完成一次、控制還原、完成重載不重播。使用完成勞動日fixture，並非完整主線或整日農務測試。

**Play Mode實際鍵盤操作（AI操作）**：四頁逐句推進，頁內維持圖片、頁末才換圖，最後旁白、淡回Morning、A移動與再次F不重播確認。不是使用者本人完整人工驗收。

**解析度檢查**：1920×1080與1280×720的實際UGUI離屏渲染，四張圖與14句中文字形／文字邊界檢查。這些 `*-ui.png` 是離屏畫面，不冒充實際鍵盤Game View。四張 `page1-game.png`～`page4-game.png` 是Play Mode期間的實際ScreenCapture Game View。

本輪檢查範圍未見新增C#編譯、NullReferenceException或MissingReferenceException；既有Unity AI服務錯誤與字型Importer警告不屬本輪修復，不宣稱整個Console零警告。未重新驗證完整農務／NPC／場景旅行回歸、打包建置與首次玩家閱讀節奏。

## 四頁Play Mode畫面

![少量配給](ration-art-review/page1-game.png)
![父母提出疑問](ration-art-review/page2-game.png)
![管理員拒答](ration-art-review/page3-game.png)
![危險的質問](ration-art-review/page4-game.png)
