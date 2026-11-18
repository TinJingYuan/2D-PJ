# 父母質疑糧食配給

> 2026-10-27：已修正為四張正式插畫與同圖逐句閱讀。以下保留初版接入紀錄，純文字呈現與缺圖描述已由 [正式插畫修正](PARENTS_RATION_ILLUSTRATIONS.md) 取代，請以新版文件及四頁Game View截圖驗收。

2026-10-26；本輪只接續此四頁，不製作父母被帶走、失蹤、調查或糧倉劇情。以下路徑相對專案根目錄。

## 接入及操作

New Home Morning：完成勞動日、配給並返回住所，原床邊休息 → 原三頁 WeeksLaterHome → 原 WEEKS_LATER_HOME_DONE 廣播 → ParentsRationQuestion 四頁 → 淡回 Morning，恢復移動。選擇此處因原第三頁已交代數週勞動、配給減少；不用在首次 Assembly 提前觸發。New Home／Assembly／農地 Scene 未修改。

沿用固定 IllustratedStoryCanvas、中文字型與 IllustratedStoryPlayer，不新增地圖、角色、Runtime UI 或平行劇情管理器。沒有合適插畫，四頁使用素色底與既有 TMP 文字面板；角色名加粗，對話文字依使用者腳本順序。無圖頁擴大原面板，有圖頁保留原布局，結束還原。之後可直接在資產 pages[i].illustration 指定 Sprite，播放器可繼續複用。

F 推進，每頁淡入淡出；開場、翻頁及關閉均需放開 F，避免連跳與世界互動穿透。原 busy 鎖、HUD／提示隱藏及 PlayerMovement／Rigidbody 鎖維持。

## 進度

- LaborDayProgress.RationQuestionPage：本次執行中的頁碼；中途重載 Morning 續讀。
- 完成後 GameFlag.Set("PARENTS_RATION_QUESTION_DONE")，同名廣播留給後續事件；重載不重播。
- GameFlag 寫 PlayerPrefs，但現有 NewGameBootstrap.BeforeSceneLoad 每次遊戲啟動呼叫 GameFlag.Clear／DeleteAll，因此不能當成跨關閉遊戲的存檔。沒有擅改原保存政策。
- 結束後保留安全端點，舊休息／出門循環不恢復，不提前啟動父母被帶走事件。

## 修改清單

修改：
- Assets/Scenes/New Home Morning.unity（只有 rationQuestionStory 資產引用增加）
- Assets/CS/LaborDayController.cs（接續／恢復／完成分支）
- Assets/CS/LaborDayProgress.cs（session 頁碼）
- Assets/CS/IllustratedStoryPlayer.cs（無插畫頁沿用原面板的文字布局）
- docs/UNITY_PROJECT_MAP.md（受影響索引）

新增：
- Assets/Story/ParentsRationQuestion.asset 及 .meta
- Assets/Editor/RationQuestionSetup.cs 及 .meta（安裝工具；髒場景、已有引用與已有資料保護）
- Assets/Editor/RationQuestionValidation.cs 及 .meta（局部模擬與預覽）
- docs/PARENTS_RATION_QUESTION.md
- docs/ration-review/（局部模擬紀錄與第2～4頁實際 Game View 截圖）

舊 .meta／GUID 未替換；未修改原三頁資產與文字、其他 Scene／Prefab、任務條件、農務／配給／旅行／NPC 行為。

## 驗證

**靜態查證**：Morning YAML 除一條新資產引用外與備份逐字相同，原 GameObject／Transform／Collider／UI 引用皆保留。新資產與工具 meta 存在，沒有 CS 編譯、NullReferenceException 或 MissingReferenceException。Unity AI 套件仍有既有服務錯誤，不宣稱整個 Console 零錯誤。

**Play Mode 局部模擬通過**：完成勞動日 fixture → 原第三頁 → 新四頁；長按 F 不連跳，播放鎖移動／互動，重複 Play 拒絕；第二頁重載續讀；後續各頁順序／文字對照及文字不溢位；完成旗標與一次性完成；恢復控制；完成後重載不重播且端點正常。首輪因等待時序／尚未匯入更新的測試腳本逾時，刷新並修正測試等待後通過，未因此更改遊戲互動邏輯。

**實際鍵盤操作（AI 操作）**：以數週後已完成的預覽前提，四頁 F 推進、1920×1080 Game View 逐頁閱讀、最後淡回與 A 移動、再次 F 不重播確認。非使用者本人完整人工驗收。測試後已退出 Play Mode，PlayerPrefs 還原到測試前並比對一致。

**尚未驗證**：完整主線／整日農務回歸、所有 NPC 對話／旅行回歸、其他解析度、建置與首次玩家閱讀節奏。正式四張劇情插畫尚缺，本輪未生成。

既有 WeeksLaterStoryValidation／SettlementUiValidation 有前一階段端點假設；本事件使用新局部工具驗證，沒有重跑其完整流程或宣稱舊工具已更新。
