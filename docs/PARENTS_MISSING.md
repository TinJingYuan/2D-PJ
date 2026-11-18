# 父母失蹤 A＋B＋C（第三階段）

## 範圍與接續

- 配給質問四頁結束、既有 `PARENTS_RATION_QUESTION_DONE` 設定與廣播後，由 Morning 的 `LaborDayController.parentsMissing` 呼叫短篇旁白，再載入既有 `New Home`。
- 旁白交代「隔天傍晚搬運農具，返家將近天黑」。前一天質問、當天下午被帶走的時間一致。
- 沒有新增 Scene、插畫、NPC AI、潛行、糧倉或結局；沒有更動配給質問的四頁圖片及文字。

## Edit Mode 配置

- `New Home Morning/LaborDaySystems`：新增 `ParentsMissingController`，接既有 Dialogue、Fade、Objective；原圖文完成後交棒。重載 Morning 在已完成配給質問的勞動日狀態下可繼續接入。
- `New Home Interior/NewHomeSystems`：同一 adapter 只在第三階段旗標存在時，停用舊家庭 Quest／Evening 與父母視覺根物件，原先的父母物件與引用保留。既有 `SleepingMatInteraction`、`ExitToNewHome` 各綁床鋪、門口動作；原座標、床、門、Collider 與 Travel 引用不變。
- `New Home/ParentsMissingResidents/FrightenedNeighbor`：害怕說話的鄰居，接地 Anchor `(-4.5,-0.6)`。
- `New Home/ParentsMissingResidents/WitnessResident`：目擊者，同一 NPC 前後兩段對話，Anchor `(1.1,-0.15)`。
- `New Home/ParentsMissingResidents/OrganizationManager`：固定管理員，Anchor `(5.25,1.1)`。
- 三位 NPC 使用原有 Assembly 的兩張單人居民 Sprite／士兵 Sprite，Visual 高 .95 world units、腳底對齊 Anchor，WorldYSort 與腳部非 Trigger BoxCollider2D 均已保存。居民目前沿用既有背面素材；管理員沿用士兵外觀，未新增正式專屬角色圖。
- 室外新增三點加入原 `NewHomeSceneController.interactionPoints`；仍由同一個最近有效目標與距離檢查負責 F，沒有第二套 Trigger／Interaction Manager。
- `SettlementUI` 與原對話框未替換；僅讓原提示支援「調查床鋪／調查門口／離開住處／打聽父母的下落／詢問管理員」。

## 劇情資料與進度

- `Assets/Story/ParentsMissing.asset` 是共用、可由 Inspector 修改的對話資料；`ParentsMissingStory.cs` 僅承載資料，`ParentsMissingController.cs` 是此故事接到既有系統的局部 adapter。
- 第三階段 GameFlag 前綴 `PARENTS_MISSING_`：`STARTED`、`HOME_ENTERED`、`BED`、`DOOR`、`HOME_DONE`、`NEIGHBOR`、`WITNESS`、`MANAGER`、`RECORD_HINT`、`COMPLETED`。
- 床／門任意順序，完成對話才記線索；兩線索完成後追加離家自言自語。床完成即不再可選；門第一次調查，之後保留出門，不鎖住提前離家的玩家。
- 鄰居及居民可重讀；尚未完成調查／未詢問鄰居／未取得目擊線索時，各顯示前置台詞，不能提前取得管理員說法。管理員第一次完成才追加懷疑自言自語。
- 回訪目擊者取得調動紀錄線索；結尾淡暗旁白，設定 `PARENTS_MISSING_RECORD_HINT`、`PARENTS_MISSING_COMPLETED` 並廣播後者。HUD 指向「調查管理所的人員調動紀錄」，這是第四階段入口，沒有實作管理所調查。
- F 每句需要放開再按；整段使用既有 `BeginCutscene/FinishOpening` 移動鎖，對話結束後再恢復世界互動，避免同一 F 同時切場景。中途重載從該段對話開頭重讀，不保存逐句頁碼；已完成的段落不自動重播。
- GameFlag 沿用記憶體＋PlayerPrefs；同一次遊戲跨 Scene 保存。**既有 NewGameBootstrap 每次啟動會清除 flags，這不是跨關閉遊戲的存檔功能，本輪未改變啟動政策。**

## 工具與驗證

- `Assets/Editor/ParentsMissingSetup.cs`：`Tools/RedDust/Story/Install Parents Missing`。髒場景保護、任一目標 Scene 已有配置則整次停止，保護人工修改；不重跑其他初始化工具。
- `Assets/Editor/ParentsMissingValidation.cs`：局部 Play Mode 模擬及從配給最後頁的鍵盤預覽。模擬包含測試傳送、Input System 排隊送鍵及僅測試旗標的清除，不能稱為人工走完全程。執行前備份 PlayerPrefs，結束後還原。
- 靜態查證：三個 Scene 原有 Transform 全數保留（41/41、45/45、45/45），原床／門點未移動、既有資產 GUID 保留。固定 NPC／Collider／互動引用已永久保存。
- **Play Mode 模擬通過**：配給末頁接入、放開再按 F／移動鎖、空屋狀態、門先查與提前出門、前置管理員台詞、跨場景保留線索、床門任意順序、鄰居重讀、目擊／管理員／懷疑／回訪紀錄／結尾、完成後重載不重播、HUD 與離開範圍隱藏提示。見 `stage3-review/simulation.txt`。
- **Play Mode 實際鍵盤操作（AI）通過**：從配給最後一頁 fixture 開始，實際 F 讀完四頁末段 → 兩句時間交代 → 步行進屋 → 三句自言自語 → 步行調查床、門 → F 出門 → 步行詢問鄰居 → 目擊者 → 管理員與懷疑 → 回訪同一目擊者 → 結尾四句 → 恢復移動，HUD 指向管理所紀錄；1920×1080 Game View 本次所有對話可讀，未見溢出。這不是從遊戲第一天開始的完整回歸／首次玩家體驗。
- **Console 實際檢查**：本次鍵盤驗證結束為 21 logs、2 個 Metal memoryless depth load/store 警告、0 Error；未見新的 NullReference／MissingReference。
- Game View 圖：`stage3-review/A-bed-prompt.png`（模擬位置 fixture）、`stage3-review/B-witness-complete.png`（模擬完成）、`stage3-review/C-keyboard-completed.png`（本輪實際鍵盤走完後）。測試傳送後立即切場景的舊 C 截圖只得到載入黑幕，已捨棄，不能當作完成畫面。
- 原遊戲 PlayerPrefs 已在測試前備份，測試結束還原；固定 Scene 配置不受測試移動影響。

## 尚待完善

- 沒有可直接沿用的室內循環音樂 AudioSource（序列化列表為空），本輪保持安靜，未添加新音效。
- 居民／管理員使用既有角色圖，專屬正面圖與正式傍晚光線尚未製作。
- 陌生玩家尋路體驗、完整前置農務回歸、建置與跨關閉遊戲存檔不在本輪驗收範圍。

## 本輪檔案清單

- Scene：`Assets/Scenes/New Home.unity`、`New Home Interior.unity`、`New Home Morning.unity`。
- 新增：`Assets/CS/ParentsMissingStory.cs`、`ParentsMissingController.cs`、`Assets/Story/ParentsMissing.asset`、`Assets/Editor/ParentsMissingSetup.cs`、`ParentsMissingValidation.cs`，及 Unity 為它們生成的 `.meta`。
- 局部修改：`Assets/CS/LaborDayController.cs`（原事件完成接點）、`NewHomeTravelController.cs`（僅第三階段的 DayEnded 放行）、`NewHomeInteractionPoint.cs`（派送故事動作）、`CultivationPresentation.cs`（原聚落提示文字）。
- 文件／證據：`docs/UNITY_PROJECT_MAP.md`、本文件、`docs/stage3-review/`。沒有修改任何共用 Prefab、既有 Sprite、Input 設定或其他 Scene。
