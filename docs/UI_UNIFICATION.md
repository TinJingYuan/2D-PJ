# 聚落四場景 UI 統一與驗證

日期：2026-10-25。以下路徑均相對 Unity 專案根目錄。唯一視覺基準為本輪開始時的 `Assets/Scenes/Cultivation Area.unity`。

## 修改前差異與處理
- **共同設定已一致**：五場景均使用 Screen Space Overlay、1920×1080／Match .5、NewHomeUI 字型及 InputSystemUIInputModule。一般 NPC 對話已是名稱30／內文32／提示24字，背景 RGBA(.04,.04,.03,.94)，位置一致；保留原對話元件及序列化引用，不重建。
- **New Home**：原任務是單一 QuestText／黑底面板，F 是舊圖片；改由共用的 ObjectivePanel／TargetPrompt 呈現，原 QuestText 保留為控制器文字來源、停用其 Renderer。0/3 進度沿用原任務數字。抵達／建屋插畫旁白由36統一至32，插畫及劇情原文不變。已取消的戶外父母互動沒有恢復。
- **New Home Interior**：同上；父母與床、門的互動判定不變。將既有休息／本日結束 UI 預先保存至 EndingCanvas/EveningRestUI，使用農地對話面板位置／字型／背景；選項顏色沿用農地橄欖色與按鍵底色。原鍵盤選項及回呼保留。
- **New Home Assembly**：原任務是單一文字、F 提示由 LaborDayController 在執行時建立。改用已保存的共用 HUD／F 提示，原 objective 引用保留，不改集合、對話及散隊條件。
- **New Home Morning**：同 Assembly；保留早晨喊話、出門、返回休息與三頁圖文。圖文播放時 HUD／F 隱藏，原 IllustratedStoryCanvas 不重建。
- **基準農地**：未改存 Scene，雜湊與修改前相同。CultivationPresentation 的原農地分支保留；新欄位未在農地綁定。未改農務、NPC、任務數量、進度／廣播／旅行與玩家控制。

## 共用與固定配置
- `Assets/prefab/UI/SettlementUI.prefab`：由農地現有 FieldInteractionUI 複製視覺與元件後建立，四個目標 Scene 各有一個 Prefab instance；農地自身不改用此 Prefab。HUD 450×206／左上26邊距、章節18／標題最高32／說明23／數量24，F 提示330×50、按鍵22／動作24、目標偏移(0,68)／淡入淡出 .15 秒，配色及背景來自農地。長標題只在既有寬度內縮至24，不改任務內容。
- 原 QuestText 及舊 Prompt Image 保留引用，只隱藏渲染；不刪除 GameObject。原任務文字拆分為標題／說明／數量顯示，不另建任務或互動管理器。
- CultivationPresentation 讀取原 controller／quest 已寫出的文字、InteractionPromptUI 已選定的 Target；不讀新輸入、不選第二個目標、不寫任務狀態。
- LaborDayController.savedPrompt／settlementPresentation 只在 Morning／Assembly 指向固定 UI，跳過舊 Runtime BuildPrompt；農地仍由 WorkSite 供應原提示。
- NewHomeEveningController.savedPanel 等只綁定固定的原選單對應元件，並綁定原 ConfirmRest／CancelRest；其他尚未遷移的舊場景保留原回退行為。New Home 上原停用的 Evening Controller 也保存了 UI，避免 Awake 建立固定 UI。
- 一般對話採保留場景物件並統一參數，避免更換多個 DialogueTextController／UnityEvent 引用。沒有新增 Prefab Variant，沒有新增平行 UI 系統。

## 實際檔案清單
修改：
- `Assets/Scenes/New Home.unity`
- `Assets/Scenes/New Home Assembly.unity`
- `Assets/Scenes/New Home Interior.unity`
- `Assets/Scenes/New Home Morning.unity`
- `Assets/CS/CultivationPresentation.cs`（其他聚落 UI 的只讀顯示分支；原農地分支保留）
- `Assets/CS/InteractionPromptUI.cs`（只讀 CurrentTarget，原顯示與互動行為不變）
- `Assets/CS/LaborDayController.cs`（固定提示引用、提示呈現呼叫、避免銷毀固定 Canvas）
- `Assets/CS/NewHomeEveningController.cs`（固定 UI 引用與 UI 選項顏色；原狀態與流程不變）
- `docs/UNITY_PROJECT_MAP.md`

新增：
- `Assets/prefab/UI/SettlementUI.prefab` 及 .meta／資料夾 .meta
- `Assets/Editor/SceneUiAudit.cs` 及 .meta（五場景唯讀差異檢查）
- `Assets/Editor/SettlementUiSetup.cs` 及 .meta（Edit Mode／髒場景保護；既有配置與 Prefab 不覆寫）
- `Assets/Editor/SettlementUiValidation.cs` 及 .meta（局部模擬、續測、單場景預覽與截圖）
- 本文件與 `docs/ui-review/` 測試紀錄／截圖。

沒有新增美術／字型／圖片生成，未改 `Cultivation Area.unity`、既有 Prefab、Quest、Progress、GameFlag／GameBroadcast、玩家移動或場景載入判定。既有 .meta/GUID 保留。

## 靜態查證
- 四場景原有 Scene object ID 全部保留；所有原有 World Transform、SpriteRenderer、Rigidbody2D、Collider YAML blocks 與修改前一致。
- 原 QuestText、對話 Root／Portrait／Name／Content／Hint 引用保留；只新增 UI 綁定。
- NewHomeSceneController、NewHomeQuestController、NewHomeTravelController、CultivationWorkSite、LaborDayProgress、NewHomeProgress、KeyHintController 與基準 Cultivation Area Scene 的雜湊與修改前相同。
- UI Prefab／新 Script 的 .meta 與場景引用已保存；未新增 Missing Reference，未更改原 EventSystem 或按鍵映射。

## Play Mode 局部模擬
使用真實 F／Space／方向／Enter 分支，透過模擬移動與鍵盤輸入；不等於使用者本人完整人工驗收。

- **New Home**：抵達旁白可關閉；共用 HUD／F 顯示；三處木材 F 收集、0/3→3/3、交付、建屋旁白關閉、任務更新、F 進入 Interior 通過。戶外父母不作測試，因原配置已停用。
- **Interior**：母親／父親 F 對話、Space 關閉、廣播與2/2更新；床邊 F 開選單、預設「再等一下」＋Enter 取消、再次開選單、方向選擇＋Enter 休息、夜間卡片＋Space 切 Morning 通過。Esc 另見剩餘問題。從 New Home 入屋已模擬驗證；室內門向外返回另以實際步行／F 按鍵補查。
- **Morning**：早晨對話關閉、HUD／固定 F、出門→Assembly 通過；返回休息→三頁圖文、播放中 HUD／F 隱藏、結束恢復控制與端點通過。
- **Assembly**：集合 F／工作分配對話、散隊與任務更新、工作組 F／對話→農地通過；返回後 F 入屋→Morning 通過。
- **Cultivation**：原 HUD／提示、報到 F／對話、一次清理與1/4／Before-After 通過；其餘農務使用完成狀態 fixture，僅隔離驗證原回報、配給、返回 Assembly 分支。未將 fixture 當成完整農務流程驗收。
- 重複 Canvas 檢查、沒有 Runtime LaborInteractionPrompt、對話／過場遮罩時 HUD 隱藏、固定 UI 跨 Scene 不殘留通過。
- 首次木材提示檢查因換目標當幀尚未淡入而誤判；修正驗證工具逐目標等待後通過，未為此改動互動程式。

## 實際鍵盤操作（AI 操作）
預覽工具只將角色放在既有有效目標附近並關閉開場，之後使用實際鍵盤操作，不是完整步行驗收。
- New Home：實際 F 收集一處，畫面木材消失、F 隱藏、HUD／進度條更新1/3。
- Interior：實際 F 開母親對話，Space 逐句關閉；HUD 恢復且計數1/2。另實際步行到門口按 F，確認返回 New Home。
- Morning：實際 F 從門口切 Assembly。
- Assembly：實際 F 開集合對話，Space 逐句繼續，未見 HUD 重疊。
- Cultivation：實際 F 報到，Space 關閉兩句對話，原面板顯示正常。

## 解析度與畫面
- 1920×1080、1280×720：五場景實際 UGUI 離屏渲染及可見文字溢位檢查通過。固定 UI 的 CanvasScaler／Anchors 已確認；不是兩解析度完整人工遊玩。
- `*-1920x1080.png`／`*-1280x720.png` 是 UI 離屏對照，背景為單色，不應當成完整遊戲畫面。
- `*-Preview-GameView.png`／`*-GameView.png` 是實際 Play Mode Game View 截圖。修改前以唯讀 audit 記錄差異，未保留四場景完整修改前 Game View 截圖。

修改後與基準畫面：

![Cultivation 基準](ui-review/Cultivation_Area-Preview-GameView.png)
![New Home](ui-review/New_Home-Preview-GameView.png)
![New Home Assembly](ui-review/New_Home_Assembly-Preview-GameView.png)
![New Home Interior](ui-review/New_Home_Interior-Preview-GameView.png)
![New Home Morning](ui-review/New_Home_Morning-Preview-GameView.png)

## 剩餘問題／未驗證
- **既有 Esc 衝突**：QuitGame.Update 對 Esc 直接退出 Play／遊戲，與休息選單原 Esc 返回衝突。未改全域按鍵或玩家操作；本輪用原選項＋Enter 驗證取消。建議後續獨立處理 UI modal 與全域退出的優先順序。
- UI 本輪測試未見新編譯錯誤、NullReferenceException 或 MissingReferenceException。既有 Unity AI ScriptableSingleton／訂閱錯誤仍可出現，離屏渲染有 Metal depth 警告，不宣稱整個 Console 完全零訊息。
- 所有台詞的逐句人工驗收、完整農務日、全部廣播條件、滑鼠選單、兩解析度完整步行遊玩與建置未全部重測。
- 舊地板／牆／部分世界 Layout 仍為 Runtime／DontSave 預覽，不在本輪 UI 範圍內。
- 已退出 Play Mode；測試前 PlayerPrefs 於收尾還原，不保存測試 fixture。
