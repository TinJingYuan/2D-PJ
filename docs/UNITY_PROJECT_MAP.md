# Unity 專案索引

查證日期：2026-10-23；室內家具與局部走位驗證更新於 2026-10-25。所有檔案／目錄路徑均相對於 Unity 專案根目錄（包含 `Assets/`、`Packages/`、`ProjectSettings/` 的目錄），不以文件所在的 `docs/` 為基準；GameObject 階層及 Editor 選單名稱不是檔案路徑。
基礎索引來自檔案、Scene／Prefab YAML 的 Script GUID、序列化引用及必要 C#；後續功能驗證依下方各段標註範圍與方式。下文「已配置」不等於已通過執行測試；Component enabled 也不代表父物件 active。

驗證分類統一為：**靜態查證**＝檔案、配置與引用檢查；**模擬測試**＝腳本／模擬輸入驗證（即使在 Play Mode 執行，也不等於人工操作）；**Play Mode 人工驗證**＝實際操作遊戲。各類只支持已驗證範圍，不得將未測試功能標為完成驗收。

## 版本、建置與定位入口
| 項目 | 已查證位置／內容 |
| --- | --- |
| Unity | `ProjectSettings/ProjectVersion.txt`：6000.5.10f1（3bd4f66ad299） |
| 套件 | `Packages/manifest.json`：Input System 1.20.0、URP 17.5.0、UGUI 2.5.0、Cinemachine 3.1.7 |
| Input | `ProjectSettings/ProjectSettings.asset`：activeInputHandler=2（Both）；`Assets/InputSystem_Actions.inputactions` 存在。`PlayerMovement` 直接讀 Keyboard／Gamepad，不能假設所有互動使用此 actions 資產 |
| 全域 Scene List | `ProjectSettings/EditorBuildSettings.asset`：16 個啟用場景（啟動選單＋15 個主線場景）；第一個為 GameStart，故事從學校開始 |
| Build Profiles | `Assets/Settings/Build Profiles/macOS.asset`、`Assets/Settings/Build Profiles/macOS 1.asset`：均 overrideGlobalSceneList=0；目前 Editor 活躍 Profile 待確認 |
| 渲染設定 | `Assets/Settings/UniversalRP.asset`、`Assets/Settings/Renderer2D.asset` |
| 遊戲程式／工具 | `Assets/CS/`、`Assets/Editor/` |
| 自製 Prefab／美術 | `Assets/prefab/`、`Assets/Art/`、`Assets/image/`、`Assets/Animation/`、`Assets/Fonts/`；工作地塊資產在 `Assets/LaborDayAssets/` |

`Assets/Scenes/First.unity` 仍被 Build Settings 停用列引用，但該檔案未找到，不列為可用遊戲場景。另有 `Assets/Settings/Scenes/URP2DSceneTemplate.unity` 及套件示範場景，不計入正式遊戲場景。

## Scene → 核心 Controller
本表 Controller 檔案均在 `Assets/CS/<名稱>.cs`；名稱依 GUID 對照，不靠物件名稱推測。

| Scene | 實際路徑 | 核心 Controller／主要物件 |
| --- | --- | --- |
| GameStart | `Assets/Scenes/GameStart.unity` | GameStartMenu；顯示繼續／新遊戲及重置確認。 |
| 學校 | `Assets/Scenes/學校.unity` | `DialogueManager`：DialogueTextController、BroadcastResponder；`書包`：PickupItem；SceneDoorTrigger |
| Street_Day1 | `Assets/Scenes/Street_Day1.unity` | `DialogueManager`：DialogueTextController、BroadcastResponder；CameraFollow、SceneDoorTrigger、InteractionPromptUI |
| Home_Day1 | `Assets/Scenes/Home_Day1.unity` | `ReturnHomeDialogueManager `（名稱含尾端空白）：ReturnHomeDialogueStarter、DialogueTextController、BroadcastResponder；`EndDialogueTrigger`：QuestCompleteDialogueTrigger；`EndingCanvas`：ChapterEndingController |
| 市場 | `Assets/Scenes/市場.unity` | `QuestManager`：QuestObjectiveUI（這是 GameObject 名稱，並非 QuestManager.cs）；VendorDialogueTrigger、PickupItem；Fishball／Vegetable／MeatDialogueManager：DialogueTextController |
| Home_Day2 | `Assets/Scenes/Home_Day2.unity` | `ReturnHomeDialogueManager `：HomeDay2Guidance；ReturnHomeDialogueStarter 已停用；DialogueTextController、BroadcastResponder、SceneDoorTrigger |
| Street_Day2 | `Assets/Scenes/Street_Day2.unity` | `SoldierDialogueManager`：StreetDay2Guidance 與兩個 DialogueTextController；`Soldier`：VendorDialogueTrigger；`CutsceneSystem`：ChapterEndingController、DialogueTextController、BroadcastResponder |
| New Home | `Assets/Scenes/New Home.unity` | `NewHomeSystems`：NewHomeSceneController、NewHomeArrivalController、NewHomeTravelController；`QuestController`：NewHomeQuestController；`WoodCompletionCutscene`：NewHomeCompletionCutscene；NewHomeEveningController 已停用 |
| New Home Interior | `Assets/Scenes/New Home Interior.unity` | `NewHomeSystems`：NewHomeSceneController、NewHomeTravelController、NewHomeEveningController、NewHomeInteriorRoom、NewHomePhysicsPolish；`QuestController`：NewHomeQuestController；NewHomeArrivalController 已停用 |
| New Home Morning | `Assets/Scenes/New Home Morning.unity` | `LaborDaySystems`：LaborDayController(area=0)、LaborDayLayout(area=0)、NewHomeInteriorRoom、NewHomePhysicsPolish |
| New Home Assembly | `Assets/Scenes/New Home Assembly.unity` | `LaborDaySystems`：LaborDayController(area=1)、LaborDayLayout(area=1) |
| Cultivation Area | `Assets/Scenes/Cultivation Area.unity` | `LaborDaySystems`：LaborDayController(area=2)、CultivationWorkSite、NewHomePhysicsPolish；LaborDayLayout 停用且 bakedField=1；`FieldInteractionUI` 已保存 |
| ManagementOfficeInterior | `Assets/Scenes/ManagementOfficeInterior.unity` | `NewHomeSystems`：NewHomeSceneController、OfficeInfiltrationController；`ManagementOfficeRoom`：背景、家具碰撞、RegisterInteraction、TransferFilesInteraction、OfficeExitInteraction；沿用 SettlementUI／Dialogue／ChapterEnding |

初稿候選名 `School`、`Streets`、`Market`、`Home`、`Streets_Day2` 不應作為載入名稱，請使用上表實際名稱。

## 主要系統與依賴
| 系統 | 已查證 Script 路徑 | 用途／關係 |
| --- | --- | --- |
| 城市任務 | `Assets/CS/PickupItem.cs`、`Assets/CS/QuestObjectiveUI.cs`、`Assets/CS/QuestCompleteDialogueTrigger.cs` | 拾取、PlayerPrefs 任務計數、完成後廣播；市場 UI 使用 questId 對應 Quest_Progress_／Quest_Complete_ |
| 對話／操作 | `Assets/CS/DialogueTextController.cs`、`Assets/CS/StoryInput.cs`、`Assets/CS/WorldInteractionTrigger.cs` | F 啟動互動或拾取；Space 推進對話與圖文；滑鼠選回應（數字 1～3 為快捷鍵）；可取消的文件檢視用 Esc。早期 Scene 的 Trigger 由 InteractionPromptUI 選最近有效目標；New Home／LaborDay 沿用既有距離與優先順序。 |
| 對話選項 | `Assets/prefab/UI/DialogueChoices.prefab`、`Assets/CS/DialogueChoicePanel.cs` | 共用 2～3 個 UGUI 按鈕，在 Home_Day1（父親）、Street_Day2（道路士兵）、Cultivation Area（帶隊居民）及 GrainWarehouseExterior（出示轉運證據）由 DialogueTextController 綁現有資料；Space 於選項顯示期間暫停推進。 |
| 中文 TMP | `Assets/Fonts/NewHome/NewHomeUI.asset`、`Assets/Fonts/NotoSansTC-VariableFont_wght SDF.asset`、`Assets/TextMesh Pro/Resources/TMP Settings.asset` | NewHomeUI 預存正式內容字形並登記為全域後備；兩個 Noto 字型資產皆可擴充圖集。Street_Day2 的 CutsceneSystem/StoryText 使用 NewHomeUI。 |
| 廣播與旗標 | `Assets/CS/KeyHintController.cs`、`Assets/CS/BroadcastResponder.cs` | **GameBroadcast、GameFlag 同在 KeyHintController.cs 內**，無獨立檔案。GameBroadcast 支援 pending 跨場景訊息；Responder 接收後執行事件；GameFlag 透過 StoryProgress 存取正式進度；Editor Play 使用隔離的記憶體 |
| 新遊戲初始化 | `Assets/CS/AssetsCSNewGameBootstrap.cs` | 類別名 NewGameBootstrap；啟動初始化只處理記憶體與切場監聽。正式新遊戲只在明確選擇後重置故事資料；StoryProgress 只刪本作進度鍵並停止讀取舊格式，不清除其他 PlayerPrefs |
| 通用切場／過場 | `Assets/CS/SceneDoorTrigger.cs`、`Assets/CS/ChapterEndingController.cs` | targetSceneName／nextSceneName、淡黑、pending 廣播；必須查實際序列化目標及 UnityEvent |
| 城市引導 | `Assets/CS/HomeDay2Guidance.cs`、`Assets/CS/StreetDay2Guidance.cs` | 出門與士兵互動引導，依旗標／廣播推進 |
| 住所任務 | `Assets/CS/NewHomeQuestController.cs`、`Assets/CS/NewHomeProgress.cs` | 木材、交付、建屋、父母晚間狀態；NewHomeProgress 是記憶體狀態，正式版會保存並還原快照 |
| 住所互動 | `Assets/CS/NewHomeSceneController.cs`、`Assets/CS/NewHomeInteractionPoint.cs` | interactionPoints 陣列篩選最近可用點，依 interactionRadius 距離判斷，按 F 執行；不是一律由 BoxCollider2D 觸發 |
| 住所過場／旅行 | `Assets/CS/NewHomeArrivalController.cs`、`Assets/CS/NewHomeCompletionCutscene.cs`、`Assets/CS/NewHomeTravelController.cs`、`Assets/CS/NewHomeEveningController.cs` | 抵達宣告、建屋圖文、住處進出、晚間休息；共用 ChapterEndingController、DialogueTextController 與廣播 |
| 勞動日 | `Assets/CS/LaborDayController.cs`、`Assets/CS/LaborDayProgress.cs`、`Assets/CS/LaborDayLayout.cs` | area=0/1/2 對應 Morning/Assembly/Field；報到、集合、回報、配給、旅行與 UI。Progress 維護工作／事件狀態，正式版由 NewGameBootstrap 保存並還原快照 |
| 農地呈現 | `Assets/CS/CultivationPresentation.cs` | 農地分支只讀 LaborDayProgress；聚落分支讀原 sourceObjective 文字與 InteractionPromptUI.CurrentTarget。控制共用 HUD／目標旁 F 提示淡入淡出；由原 Controller 選目標，不管理任務狀態或另做互動判定 |
| 農地工作 | `Assets/CS/CultivationWorkSite.cs` | 由 LaborDayController.workSite 委派；Clearing[4]→Tilling[6]→Sowing[6]、1.5 秒按住 F、最近點距離判斷、鬆開／離開取消、居民與巡查一次性事件；回報條件依 LaborDayProgress.CanReport |
| 玩家／顯示 | `Assets/CS/PlayerMovement.cs`、`Assets/CS/WorldYSort.cs`、`Assets/CS/NewHomePhysicsPolish.cs` | PlayerMovement.FixedUpdate 設 Rigidbody2D.linearVelocity；WorldYSort 管理前後排序；PhysicsPolish 有 runtime 補元件行為，不能當成全部已烘焙 |
| 提示／攝影機 | `Assets/CS/InteractionPromptUI.cs`、`Assets/CS/CameraFollow.cs`、`Assets/CS/KeyHintController.cs` | 原 F 提示、鏡頭跟隨與操作引導；勞動場景另由 LaborDayController 管理提示 |

## 重要 GameObject 與必要引用
- **New Home**：`NewHomeSystems` 的 interactionPoints 實際只引用 `Wood_01`、`Wood_02`、`Wood_03`、`WoodDelivery`、`Residence`。`NewHomeTravelController` 引用 QuestController、EndingCanvas、Residence、WoodDelivery、FamilyInteractionPoints 與三個木材點。`Residence/Residence_Hut_Art` 是住宅視覺；Residence 初始 inactive，完成建屋後由流程顯示。父母互動 Component 及對話已停用，FamilyInteractionPoints 初始 inactive；不要從名字推論仍可互動。
- **New Home Interior**：interactionPoints 為 `MotherInteraction`、`FatherInteraction`、`SleepingMatInteraction`、`ExitToNewHome`；FamilyInteractionPoints active，父母互動 Component enabled。`FatherVisual`、`MotherVisual` 已存在。室內與室外父母設定不同，不應互相套用。另殘留木材／建屋相關序列化物件，是否可清理由後續專項確認。
- **New Home Morning／Assembly／Cultivation Area**：LaborDaySystems 持有 player、transition、dialogue、objective、layout；objective 指向 `QuestText`。其 DialogueTextController 停用自動 Update，由 LaborDayController.Talk 主動顯示。不要單憑 enabled=0 刪除。
- 同款軍人共用 `Assets/Animation/Soldier_Animator.controller` 與 Soldier_Idle／Walk／Run Clip。去背圖集位於 `Assets/Art/RedDust/Soldier_*_Sheet.png`，各 .meta 記錄原圖。Street_Day2、New Home、New Home Assembly、Cultivation Area 的士兵已綁定；巡邏角色由 `Assets/CS/SoldierStandIdle.cs` 依移動量切換，Run 需明確奔跑訊號。
- 鄉村士兵以視覺子物件校正至世界縮放 0.338，Idle 高約 0.786–0.796 Unity 單位。原碰撞物件、巡邏根與互動引用保留。Street_Day2 沿用城市關卡尺度。
- **New Home Assembly**：`Residence/Residence_Hut_Art` 存在；FamilyInteractionPoints inactive。群眾／軍人階段顯示由 LaborDayLayout.RefreshProgress 管理，部分位置來自程式靜態點。
- **Cultivation Area**：`LaborDaySystems/CultivationWorld`、`LaborDaySystems/LaborWorkPoints` 與 `FieldInteractionUI` 已保存於 Scene。工作點為 `Clearing_1..4`、`Tilling_1..6`、`Sowing_1..6`；每點 anchor 與 before/after 由 CultivationWorkSite 陣列引用。視覺含 Weeds／Stone→ClearedGround、UntilledSurface→TurnedEarth、SeedMarks。
- **清理點布局／正式素材**：Anchor 與任務引用保留，Clearing_1=Weed_A→Soil_A、Clearing_2=Rock_A→Soil_B、Clearing_3=Weed_B→Soil_A、Clearing_4=Rock_B→Soil_B。獨立透明 PNG 在 `Assets/LaborDayAssets/Clearing/`：`Clearing_Weed_A.png`、`Clearing_Weed_B.png`、`Clearing_Rock_A.png`、`Clearing_Rock_B.png`、`Clearing_Soil_A.png`、`Clearing_Soil_B.png`。Sprite Single、PPU 100、Bilinear、無壓縮；Before 底部中央 Pivot／Ground order 8，After 中央 Pivot／Ground order 6、不透明顯示。既有 F Prompt 仍依 before 名稱 Stone 判定石塊；物件名稱不因美術替換更動。正式素材已檢查真實 Alpha 及 Scene／Game View；局部 Play Mode 模擬測試通過 F 清理 4/4 與前後視覺狀態切換，非完整人工步行驗收。
- **農地 UI／操作回饋**：`FieldInteractionUI/ObjectivePanel` 保存 Chapter、原 QuestText、Description、ObjectiveProgress/Count/Track/Fill；`TargetPrompt` 保存 Keycap、原 FPrompt、TillingProgress，另有 WorkCompletion。CanvasScaler 參考 1920×1080、Match=0.5，沿用原中文字型。CultivationWorkSite.presentation 指向 Canvas 上的 CultivationPresentation；提示只選最近有效點、0.15 秒淡入淡出，對話／切場隱藏。清理標明拔草或搬石，翻土標明按住 F，階段完成時 WorkCompletion 顯示一次簡短回饋。清理晃動 0.18 秒後切換；翻土／播種完成有短暫縮放與 +1，工作 Anchor 未移動。翻土／播種視覺改用既有不規則 Soil_A/B；SowingSoilGuide 及五個 SeedMarks 是已保存的地面痕跡，不是幼苗。
- **巡查與 UI**：CultivationWorkSite.soldier 指向 `監督士兵`；patrolWaypoints 指向 `PatrolWaypoint_1..2`；prompt 指向 `FPrompt`，holdFill 指向 `Fill`，holdBar 指向 `TillingProgress`。現有場景互動距離 0.85、翻土 1.5 秒。
- **配給**：CultivationWorld 固定保留 RationTable 與獨立 InteractionArea。RationTable_Visual 使用 `Assets/Art/RedDust/Props/RationTable_Standard.png` 與 WorldYSort；原桌身 Collider 尺寸保留；桌與 InteractionArea 移至左下方岩石旁的空地（-3.75, -1.8）。LaborDayController 用既有 1.2 距離並讀取序列化 InteractionArea 中心，未完成工作或未回報時，靠近木桌顯示無 F 鍵資訊；回報後才顯示可用的領取配給。
- **室內家具／預覽**：兩個室內 Scene 的 NewHomeInteriorRoom.bakedFurniture=1；固定 `NewHomeSystems/InteriorFurniture/SleepingMat/NewHome_Bed_Art`（Morning 父物件為 LaborDaySystems）及 `InteriorFurniture/Doorway/NewHome_Doorway_Art` 已保存。Sprite 在 `Assets/Art/RedDust/Props/NewHome_Bed.png`、`NewHome_Doorway.png`；PPU 100、Single、Bilinear、無壓縮、真 Alpha。床 Solid BoxCollider2D 2.208×1.17，WorldYSort 沿用原前緣接地點；門可通行，原休息／出口互動點未移動。NewHomeInteriorRoom 仍建立 DontSave 的 RoomPreview 地板與牆，bakedFurniture 只跳過已替換的床／枕頭／門檻，不代表全室內已完成 Editor-first 遷移。

## 聚落 UI 統一（2026-10-25）
- 唯一基準是原 Cultivation Area 的 FieldInteractionUI；`Assets/prefab/UI/SettlementUI.prefab` 為其視覺複用版本，New Home／Assembly／Interior／Morning 各保存一個 instance，Canvas order80、1920×1080／Match .5；農地不換 Prefab、不改存 Scene。
- 四 Scene 原 QuestText／對話／舊 Prompt Image 均保留引用。QuestText 與舊提示 Image 只停用渲染；CultivationPresentation.sourceObjective 讀原文字拆為標題／說明／原數量進度，homeController 讀原選定提示 Target。沒有新增任務或互動管理器；一般 NPC 對話原先已一致（NewHomeUI、30／32／24字級），保留物件只統一必要參數，插畫旁白36→32、不改內容。
- LaborDayController.savedPrompt／settlementPresentation 僅在 Morning、Assembly 綁定固定 UI，跳過舊 Runtime BuildPrompt；農地仍由 WorkSite 提供。NewHomeEveningController.savedPanel／savedHeading／savedBody／savedHint／savedRestButton／savedCancelButton 綁定 `EndingCanvas/EveningRestUI`，只在指定 New Home／Interior 保存，沿用原休息／取消與夜間流程。
- `Assets/Editor/SceneUiAudit.cs`（唯讀五場景比對）、`Assets/Editor/SettlementUiSetup.cs`（Unify Four Settlement Scenes；髒場景／已有配置保護）、`Assets/Editor/SettlementUiValidation.cs`（局部模擬、從 Interior 續測、單場景預覽）。不重跑農地初始化工具；一般 Editor Play 現已隔離正式存檔。
- **靜態查證**：四 Scene 原物件 ID、World Transform／Sprite／Collider／Rigidbody blocks 保留；NewHomeSceneController、Quest、Travel、WorkSite、Progress、KeyHint／Broadcast 邏輯及基準農地 Scene 雜湊未變。
- **局部 Play Mode 模擬**：三處木材／交付／建屋→室內、父母對話2/2、床選單 Enter 取消／確認→Morning、早晨→Assembly、集合／工作組→農地、報到／一次清理1/4、完成農務 fixture 下回報／配給／返回、晨間休息→三頁圖文／端點通過；非完整農務或人工步行驗收。1920×1080／1280×720 UGUI 離屏與文字溢位檢查通過，非兩解析度全流程人工遊玩。
- **實際鍵盤操作（AI 操作）**：各 Scene 局部 F／Space：木材1/3、母親對話關閉與HUD1/2、Morning出門切Assembly、集合對話、農地報到。另由室內實際步行至門口 F 返回 New Home 通過。預覽使用既有目標位置 fixture，非完整首次玩家體驗。
- **既有問題**：QuitGame 的 Esc 全域離開與休息選單 Esc 返回衝突；本輪未改玩家全域操作，使用原選項＋Enter 驗證取消。未新增編譯／Missing／NullReference 遊戲錯誤，既有 Unity AI 錯誤仍可出現。完整紀錄、差異、檔案清單及畫面見 `docs/UI_UNIFICATION.md` 與 `docs/ui-review/`。

## 重要 Prefab
| 路徑 | 已核對的內容／引用 |
| --- | --- |
| `Assets/prefab/UI/SettlementUI.prefab` | 由農地 FieldInteractionUI 複用的固定 HUD／F 提示，四聚落 Scene 使用；原 sourceObjective 及 Controller 由 Scene override 綁定 |
| `Assets/prefab/主角.prefab` | GUID `900dc456daf90c4468137a669f014eff`；PlayerMovement、KeyHintController、RunOnlyScaler；新家園與農地 Scene 以 Prefab instance／override 使用 |
| `Assets/prefab/PickupFloatingText.prefab` | FloatingPickupPopup；PickupItem 會檢查 FloatingPickupPopup／PickupPopup 以顯示拾取回饋；各物品 popup 引用需修改時逐一確認 |
| `Assets/prefab/武裝直升機.prefab` | 檔案存在，未找到 Assets/CS 自製 MonoBehaviour 掛載；使用位置待確認 |

`Assets/JMO Assets/` 與 `Assets/TextMesh Pro/Examples & Extras/` 含第三方／示範 Prefab、Scene，非主線索引範圍；未逐一驗證。

## 場景切換關係（靜態查證）
- 學校 → Street_Day1；Street_Day1 → 學校／Home_Day1／市場；Home_Day1、市場→ Street_Day1：SceneDoorTrigger 的 targetSceneName。
- Home_Day1 → Home_Day2：EndingCanvas 的 ChapterEndingController.nextSceneName。
- Home_Day2 ↔ Street_Day2：SceneDoorTrigger；Street_Day2 → New Home：CutsceneSystem 的 ChapterEndingController。
- New Home ↔ New Home Interior：NewHomeTravelController.destination；完成建屋等狀態決定 CanTravel。
- New Home Interior → New Home Morning：NewHomeEveningController 的 nextMorningScene 預設值及休息後 LoadScene；此 Scene 未另序列化覆寫該欄位。
- New Home Morning → New Home Assembly → Cultivation Area：LaborDayController 的 homeScene／squareScene／fieldScene 與階段判定。
- 完成回報與配給後 Cultivation Area → New Home Assembly → New Home Morning；Morning 休息由 LaborDayController.EndDay 淡出後播放「數週後——逐漸安定的新家」三頁圖文；完成後接續「父母質疑糧食配給」四頁，再由下述第三階段的短旁白轉入 New Home；不新增 Scene。

以上確認配置與分支，未在本次實際走完整流程；條件、廣播先後與可達性仍需功能任務時驗證。

## 數週後圖文（2026-10-25）
- `Assets/CS/IllustratedStory.cs`（ScriptableObject pages）與 `Assets/CS/IllustratedStoryPlayer.cs`（固定 UI 播放）；資料 `Assets/Story/WeeksLaterHome.asset`，三張正式插畫 `Assets/Art/RedDust/Story/WeeksLater_1.png`～`WeeksLater_3.png`。製作與使用說明／imagegen 提示詞見 `docs/WEEKS_LATER_STORY.md`。
- 只在 `New Home Morning` 新增固定 `IllustratedStoryCanvas`（Illustration、NarrationPanel/Narration、ContinueHint）；LaborDayController 的 illustratedStory／weeksLaterStory 指向此 UI／資產。原 Transform、Collider、互動引用未變動。沿用 NewHomeUI 字型、32/24 字級與原旁白面板顏色；CanvasScaler1920×1080、Match .5。
- 接點為 Ration 後床邊休息對話的 EndDay；Finished 後未讀完重載續讀，WeeksLaterPage／WeeksLaterCompleted 同 LaborDayProgress 僅 session 保存，非磁碟存檔。播放時原 controller busy 阻擋一般互動；播放元件鎖移動、F 放開再按、逐頁淡入淡出，結束後接續配給質問；配給質問結束再交棒第三階段父母失蹤，停止舊休息／旅行循環。
- 接續接口保留 `IllustratedStoryPlayer.onCompleted` 與 `WEEKS_LATER_HOME_DONE` 廣播；目前完成三頁後由 LaborDayController 接續下列配給質疑事件。原三頁內容與休息觸發條件保留。
- **靜態查證**：三頁正式旁白／Sprite／.meta 引用與固定 UI 已保存；Morning 既有原始 GameObject／Transform 未移除或移動；其他四個相關 Scene 及 CultivationWorkSite 的雜湊與本輪前一致。
- **局部模擬測試**：完成勞動日測試前提下，經真實床邊 F／原休息對話→三頁、開場與長按 F 不跳頁、重複播放拒絕、移動鎖定／恢復、第二頁重載續讀、完成只一次、完成後重載安全端點通過；不是完整農務流程測試。三解析度 1920×1080、1600×900、1280×720 實際 UGUI 離屏渲染／中文字形與文字溢位檢查通過，非三解析度人工遊玩。
- **Play Mode 實際鍵盤操作（AI 操作）**：在完成勞動日測試前提下，F 休息／Space 關閉原對話／三次 F 逐頁與結束／A 移動恢復已確認。不是使用者本人完整人工驗收；完整農務回歸、建置及閱讀節奏仍待確認。無新增遊戲腳本例外，既有 Unity AI 套件錯誤仍在。
- `Assets/Editor/WeeksLaterStorySetup.cs`：Tools/RedDust/Story/Install Weeks Later Home，有髒場景／重複配置保護；只保存 Morning。`Assets/Editor/WeeksLaterStoryValidation.cs`：Validate Weeks Later (Simulation)、Preview From Rest (Play Mode)、Render Story Resolutions；一般 Editor Play 現已隔離正式存檔。

## 父母質疑配給（2026-10-26）
- `Assets/Story/ParentsRationQuestion.asset`：四頁使用者指定對話與四張正式插畫 `Assets/Art/RedDust/Story/ParentsRation_1.png`～`ParentsRation_4.png`（1672×941，Sprite Single/PPU100/Bilinear/無壓縮/max2048）。`dialogueLines` 句數2/4/3/5；NextLine只換文字，頁末才換圖；該資產splitIllustrationLayout啟用上70%圖／下30%原文字面板，Image保持比例不裁切。固定Canvas/Image/TMP沿用，退出還原anchors；原WeeksLaterHome不啟用新版面。
- `New Home Morning` 的 LaborDayController.rationQuestionStory 引用上述資產；勞動日返回休息 → 原 WeeksLaterHome 三頁／完成廣播 → 新四頁 → 第三階段「隔天傍晚」旁白 → New Home。其他三個相關 Scene 不增加接點，避免早於數週勞動觸發。Scene YAML 僅增加這一條資產引用。
- LaborDayProgress.RationQuestionPage 是 session 頁碼，重載 Morning 續讀；完成使用既有 GameFlag `PARENTS_RATION_QUESTION_DONE` 並送同名廣播，完成後重載不重播。GameFlag 與頁碼可由正式版「繼續遊戲」恢復；Editor 測試互相隔離。
- busy／原移動鎖與 IllustratedStoryPlayer 的放開 F 防連跳沿用；全段期間原 HUD／F 提示隱藏。四頁結束仍設定原完成旗標與廣播，接下述父母失蹤；本段本身不提前透露父母結局。
- `Assets/Editor/RationQuestionSetup.cs`：Install Parents Ration Question，只保存 Morning 引用，髒場景／已有配置／已有資料保護。`Assets/Editor/RationQuestionValidation.cs`：Validate Parents Ration Question（局部模擬）及 Preview Parents Ration Question（完成數週後 fixture）。舊 WeeksLaterStoryValidation／SettlementUiValidation 的「下一段尚未製作」端點斷言屬前一階段，本事件驗證請用新工具，不視為目前完整回歸工具。
- **靜態查證**：Morning 除新增資料引用外 byte 等同本輪前；新資產／工具 meta 存在；無新增編譯、NullReferenceException／MissingReferenceException。**Play Mode 模擬**：原第三頁銜接、長按 F、控制鎖、重複播放拒絕、第二頁重載續讀、後續頁序／文字邊界、完成一次／旗標、完成重載安全端點通過，使用完成工作日 fixture，非完整農務驗收。
- **實際鍵盤操作（AI）**：四頁 F 逐頁、1920×1080 Game View 文字完整、結束淡回、A 移動恢復與再次 F 不重播確認。完整主線／農務／NPC 回歸、其他解析度及建置未重跑。2026-10-27已補齊四張正式插畫；四頁圖文同步Play Mode局部模擬、四頁實際鍵盤逐句操作與結束恢復通過，1920×1080／1280×720離屏UI渲染文字檢查通過（非兩解析度人工全流程）。重載從該頁第一句續讀。新增 `Assets/Editor/RationQuestionArtSetup.cs` 綁圖工具，更新原RationQuestionValidation以核對14句及實際Sprite。Scene/Prefab與LaborDay控制／旗標本輪不修改。詳見 `docs/PARENTS_RATION_ILLUSTRATIONS.md`、`docs/ration-art-review/`；初版實作見 `docs/PARENTS_RATION_QUESTION.md`。

## 第三階段：父母失蹤（2026-10-29）

- `Assets/CS/ParentsMissingController.cs`（GUID `eaf307d8766894b41b306b4cacba2bba`）是局部故事 adapter；`Assets/CS/ParentsMissingStory.cs`／`Assets/Story/ParentsMissing.asset`（資料 GUID `1da2fd7f36e934af5b1fe75273a7960e`）保存共用對話。沿用 GameFlag、NewHomeSceneController 最近點選取、DialogueTextController、原 QuestText／SettlementUI 與 NewHomeTravelController，沒有另一套任務／互動管理器。
- 配置只在 `Assets/Scenes/New Home Morning.unity`、`Assets/Scenes/New Home.unity`、`Assets/Scenes/New Home Interior.unity`：Morning 的 LaborDayController.parentsMissing 接四頁配給質問完成後；室內 NewHomeSystems 綁既有 SleepingMatInteraction／ExitToNewHome；室外固定 `ParentsMissingResidents/{FrightenedNeighbor,WitnessResident,OrganizationManager}`，接地座標分別 (-4.5,-.6)、(1.1,-.15)、(5.25,1.1)，有保存的 Visual／腳部 Solid／WorldYSort。原 Scene Transform、床門／住宅與旅行引用保留。
- `PARENTS_MISSING_STARTED` 時隱藏室內 FamilyInteractionPoints、停用舊晚間／家庭 Quest，不影響此前故事；第一次門口 F 調查，後續 F 仍出門；床門任意順序。兩居民及管理員使用既有圖像，居民為背面、管理員為士兵外觀的過渡配置，未生成圖片。
- GameFlag 前綴 `PARENTS_MISSING_` 的 STARTED／HOME_ENTERED／BED／DOOR／HOME_DONE／NEIGHBOR／WITNESS／MANAGER／RECORD_HINT／COMPLETED 按對話完成寫入；跨 Scene 與正式版重新啟動保留。完成廣播 `PARENTS_MISSING_COMPLETED`；HUD「調查管理所的人員調動紀錄」是下一階段入口，未做潛行或後續揭露。
- NewHomeInteractionPoint 僅於旗標有效時派送新動作；CultivationPresentation 在原聚落提示分支顯示其動作名稱，農地分支不變。NewHomeTravelController 僅於第三階段放行舊 DayEnded 限制、跳過晚間卡片。詳細配置與驗證見 `docs/PARENTS_MISSING.md`。
- **驗證**：A→B→C 局部 Play Mode 模擬通過（含兩種調查順序與 Scene 重載）；另從配給末頁 fixture 以實際鍵盤步行／F 完整走完 A→B→C，1920×1080 Game View 可讀、結尾恢復操作，Console 0 Error／2 個 Metal depth 警告。未重跑完整前置農務、其他解析度或建置。
- `Assets/Editor/ParentsMissingSetup.cs` 有髒場景／重複配置保護；`Assets/Editor/ParentsMissingValidation.cs` 為此段局部模擬／鍵盤預覽。舊 RationQuestionValidation 的「四頁後停在 Morning」斷言已過時，不用作新端點驗收。

## 第三階段美術重用修正（2026-10-30，尚未配置／驗收）

- 五場景角色／環境規格已透過只讀 `Assets/Editor/Stage3ArtAudit.cs` 盤點；詳細數值與01～12重用決策見 `docs/STAGE3_ART_REUSE.md`。未匯入概念NPC10～12；Scene、Prefab及共用圖片／Importer本輪尚未改動。
- `Assets/Editor/Stage3VisualPolishSetup.cs` 預備以既有群眾正面／士兵替代第三階段角色，保存New Home道路、管理所與管制入口；工具尚未執行。`ParentsMissingController`／`ParentsMissingStory` 已追加可選公告／守衛動作，`requireOfficeEntrance` 未啟用前維持既有端點。預期追加 GameFlag `PARENTS_MISSING_OFFICE_GATE`，不改既有保存政策。
- `ParentsMissingValidation` 已更新為新配置的驗證預期，須完成配置後才可執行；本輪沒有新的PASS紀錄。Unity視窗控制逾時，尚待解鎖後編譯、保存、Play Mode鍵盤驗證與截圖。上節2026-10-29紀錄是舊三角色／舊端點結果，不代表本輪驗收。

## Editor 工具入口
- `Assets/Editor/NewHomeVisualPolish.cs`：Apply Saved Interior Furniture 只配置兩個室內 Scene；髒場景保護、已有 InteriorFurniture 跳過、已標記匯入設定不覆寫。Open Labor Day Start 僅在無未存變更時開啟 Morning。素材生成規格見 `docs/INTERIOR_ART_PROMPTS.md`。
- `Assets/Editor/NewHomeFoundationSetup.cs`：住所基礎配置工具。
- `Assets/Editor/StreetCutsceneSetup.cs`：街道過場配置工具。
- `Assets/Editor/CultivationExpansionSetup.cs`：`Tools/RedDust/Install Cultivation Expansion`，烘焙農地物件與工作點；本次未執行，勿為查文件重跑安裝。
- `Assets/Editor/CultivationUxSetup.cs`：`Tools/RedDust/Apply Cultivation UX Polish`；只接受已儲存的 Cultivation Area，已有 presentation 則跳過，保護人工配置；不呼叫 Expansion 安裝工具。
- `Assets/Editor/CultivationUxValidation.cs`：`Validate Cultivation UX Polish` 為本輪局部 Play Mode 模擬；`Render Cultivation UX Resolutions` 用臨時 UI 複本離屏渲染 1920×1080／1600×900／1280×720，不存 Scene、不改進度，不等於三種解析度人工遊玩。目前一般 Editor Play 使用記憶體進度，無須為此工具備份正式存檔。
- `Assets/Editor/CultivationValidation.cs`：`Tools/RedDust/Validate Cultivation Flow`（完整流程）及 `Tools/RedDust/Validate Clearing UX`（僅四點清理與前後視覺），屬模擬測試：模擬輸入／移動與重載；不是 Play Mode 人工驗證或時長驗收。驗收工具已補上場景／未儲存變更保護，重載後先檢查全部工作與事件狀態，再允許互動，避免補做工作掩蓋狀態遺失。

## 已配置、待完善與未驗證
- **靜態查證：已配置／程式存在，非完成驗收**：15 個主線 Scene；木材與住處流程；農地清理 4、翻土 6、播種 6；居民對話、半程巡查、回報、管理處儲糧配給、返回；工作點、巡查 waypoint、進度 UI 已存入 Cultivation Area。
- **農地模擬測試（2026-10-23）**：在 Unity Play Mode 執行 CultivationValidation，清理 4/4、翻土 6/6、播種 6/6、居民與巡查事件、重載後計數及事件旗標、回報、配給、返回 New Home Assembly 通過。工具已改為重載後先驗證再互動，避免遺失進度被補做掩蓋。使用傳送與模擬按鍵，不代表完整人工遊玩驗收。
- **待完善**：8～12 分鐘停留目標未確認；清理已使用正式透明 PNG；翻土／播種先沿用正式鬆土圖片縮放作為過渡視覺，專用翻土紋理／播種痕跡及拔草、搬石、翻土、播種音效待補；室內床門已替換為固定正式 Sprite，地板／牆仍為 Prototype；部分 Layout／UI／Physics 仍生成於執行期或 DontSave 預覽，不能宣稱全專案已符合 Editor-first。
- **本輪 UX 模擬（2026-10-23）**：局部清理 4/4、翻土 6/6、播種 6/6；提示淡入、離開／完成後隱藏、最近點單目標、翻土鬆開及離開取消、HUD 數字／無數量任務隱藏進度條、Before/After 切換通過。檢查了 1920×1080 實際遊戲截圖；1920×1080／1600×900／1280×720 UGUI 離屏渲染及可見字形邊界檢查通過，並修正四個文字框高度；不是三解析度人工遊玩驗收。未重跑配給／返回或完整人工步行驗收；不將模擬當成人工驗收。
- **保存方式**：城市 Quest／GameFlag 由 `Assets/CS/StoryProgress.cs` 寫入本作 PlayerPrefs；NewHomeProgress、LaborDayProgress 仍由現有控制器維護記憶體狀態，`Assets/CS/AssetsCSNewGameBootstrap.cs` 保存場景、入口、已完成工作與圖文頁索引，繼續時在載入 Scene 前還原。一般 Editor Play／Debug Start 使用隔離資料。舊資料可在第一次新遊戲前按旗標推定檢查點。
- **Play Mode 人工驗證（農地）**：已透過實際方向鍵確認角色可移動；完整步行流程、NPC／桌子碰撞阻擋、翻土鬆開與離開取消、事件不重複觸發的人工驗收仍待確認。
- **2026-10-25 實際鍵盤操作檢查**：由 New Home Morning 步行到新門框，F 出門→Assembly 集合 F／工作分配對話→步行至工作隊會合→Cultivation Area，步行靠近帶隊居民出現報到提示。兩張家具透明顯示正常。依使用者要求以當前項目收尾，未繼續本輪完整農務／配給／返家／休息驗收；床碰撞、夜間 Interior 的父母與休息、陌生玩家首次體驗及 8～12 分鐘時長仍待驗證。實際看見居民對話肖像仍為背面、農地老年居民切圖下緣疑似殘留下一人物頭部；只記錄待專項確認，本輪未改切圖或肖像。
- **其他未驗證**：建置、所有 UnityEvent、手把完整操作、人工遊玩時長及目前 Editor 活躍 Profile；農地測試期間未見新增遊戲腳本例外，Unity AI 套件有訂閱錯誤，不能宣稱整個 Console 零錯誤。

## 重複／可能未使用項目
- Street_Day2 的 SoldierDialogueManager 有兩個 DialogueTextController；New Home 系列亦有多個對話 Component。這是實際多元件配置，是否各自對應開場／主對話須在修改時看欄位與 callback，不能直接當成錯誤重複。
- 在 11 個主要 Scene 與 `Assets/prefab/` 三份自製 Prefab 中，未找到 `TitleScreenController.cs`、`GlobalUIManager.cs`、`ResetQuestOnStart.cs`、`CameraFollowBounds.cs`、`PersistentHideByFlag.cs` 的直接 Script GUID 引用；用途待確認，未檢查所有第三方／範例資源，**不得據此刪除**。
- `PickupPopup.cs` 同樣無上述直接掛載，但 PickupItem 有程式引用；靜態 Progress 與 NewGameBootstrap 也不需掛載，不能列為無用 Controller。
- LaborDayController 仍保留舊三處清理分支；現有 CultivationWorkSite 優先處理工作流程。記錄相容／遺留分支，本次未刪改。
- 兩份 macOS Build Profile 都存在且沿用全域 Scene List；不能只因設定相近認定其中一份可刪。

## 第四階段：潛入管理所（2026-11-05）

- 室外沿用 `Assets/Scenes/New Home.unity` 的 Stage3Environment／ManagementOffice；新增已保存、初始 inactive 的 `OfficeInfiltrationWorld`，僅在 `PARENTS_MISSING_COMPLETED` 後啟用。第三階段 adapter 和既有角色不刪除；第四階段開始才停用原角色與 Gate，接替互動點。
- 新室內 `Assets/Scenes/ManagementOfficeInterior.unity` 已加入全域 Scene List；從既有室內複製 UI／玩家配置，移除新 Scene 中不適用的住所流程。原 New Home Interior 未修改。背景 `Assets/Art/RedDust/Office/OfficeInterior.png` 直接取自使用者「管理所.png」，家具碰撞另存於 Scene。
- `Assets/CS/OfficeInfiltrationController.cs` 是局部流程 adapter，沿用 NewHomeSceneController 的距離／最近點、DialogueTextController、原 QuestText／SettlementUI、ChapterEndingController 和 GameFlag／GameBroadcast。`Assets/CS/NewHomeInteractionPoint.cs` 增加可選 officeStory／officeAction，舊動作保持原派送。
- `Assets/CS/StealthPatrolGuard.cs` 兩名守衛共用；EntranceGuard／PerimeterGuard 的 Approach／Escape waypoint、木料掩體 Solid Collider、視線 blocker 陣列、檢查點及安全區均已保存，可在 Edit Mode 調整。視線採距離＋前向夾角＋Physics2D Linecast 遮擋；被發現只重設位置／路線，不清除文件旗標。 潛入與逃離分別使用 12／11 秒同步路線，Waypoint Z 旋轉控制朝向，視線輪廓受相同遮擋碰撞體裁切。
- 劇情資料 `Assets/CS/OfficeInfiltrationStory.cs`／`Assets/Story/OfficeInfiltration.asset`；文件特寫 `Assets/Art/RedDust/Office/{RegisterDetail,TransferDetail}.asset` 引用 OfficeDocuments.png 的局部區域，避開圖集標籤與可辨識的生成標題，正式文字由 TMP 顯示。未將圖集整張顯示或生成新圖片。文件特寫支援 Space 翻閱、Esc 關閉；閱讀完畢才記錄調查旗標。
- F 點：室外 OfficeDoorInteraction（入口前方範圍才有效）；室內 RegisterInteraction → TransferFilesInteraction → OfficeExitInteraction。首次與再次檢視使用不同短對話；完成文件後回外部切換逃離巡邏，到住處正右側的 EscapeSafeZone（0.6, 2）播放既有章節結尾，使用半徑 0.8 的 CircleCollider2D Trigger 檢查玩家中心。 返程由 NewHomeTravelController 在既有淡入前呼叫 PrepareEscapeArrival，切換守衛與出生點並更新任務，淡入後播放逃離對話並解鎖。
- GameFlag：`OFFICE_INFILTRATION_STARTED`／`OFFICE_INFILTRATION_ENTERED`／`OFFICE_REGISTER_ABSENT`／`OFFICE_TRANSFER_CLUE`／`OFFICE_ESCAPE_STARTED`／`OFFICE_ESCAPE_INTRO`／`OFFICE_INFILTRATION_COMPLETED`。跨 Scene／被發現保留；沒有設定父母死亡旗標。正式版依場景檢查點與旗標重啟續玩，仍沿用原本的潛入／逃離出生點。
- 編輯工具 `Assets/Editor/OfficeInfiltrationSetup.cs`：Build Stage 4 有髒場景與已有／部分配置保護，禁止重跑覆寫人工調整；Check Stage 4 Configuration 只檢查引用與 Scene List。Editor 快速測試入口為 Tools → Debug → Start Stage 4 → Exterior／Interior，選擇後按 Play；舊 Preview 選單直接啟動室外。NewGameBootstrap 在 Scene Awake 前準備旗標；GameFlag 在該次測試只使用記憶體，結束 Play 清除測試旗標。
- **靜態查證（本輪）**：Unity 已完成編譯與場景保存；2 Scene／4 F 點／2 守衛的必要引用、文件 Sprite、路徑／blocker／出生點與全域 Scene List 檢查通過；Scene 本地 fileID 無遺失引用。**未執行模擬測試或 Play Mode 人工驗證**；巡邏可通行性、碰撞比例、UI／文件可讀性、F／切場與完整進出／逃離由使用者驗收。

## 第五階段：消失的真相

- 完成第四階段結尾後，`Assets/CS/TruthInvestigationController.cs` 在淡入前接替守衛與舊居民。沿用 NewHomeSceneController、DialogueTextController、SettlementUI、ChapterEndingController、GameFlag 和 GameBroadcast。
- `Assets/Scenes/New Home.unity` 的 `TruthInvestigationWorld` 包含農路旁搬運工與林邊路標。`Assets/Scenes/ForestEdgeClearing.unity` 有搬運工證言、兩座無名土堆及運輸小路。`Assets/Scenes/GrainWarehouseExterior.unity` 有大門、告示及返回林邊的路標。新增兩個場景均在全域 Scene List，兩份 macOS Profile 沿用此清單。
- `TRUTH_` 旗標依序保存搬運工線索、證言、確認父母遇害；大門與告示可任選順序，兩項皆完成才保存第五階段結尾。沿用正式新遊戲的既有重置。
- 正式視覺在 `Assets/Art/RedDust/Stage5/`：`MoundA`／`MoundB` 使用 UnmarkedMound_A／B，`TransferNotice_Visual` 與 New Home 的 NoticeBoard 共用獨立空白告示牌 NoticeBoard_Standard，`Warehouse_Visual` 使用 GrainWarehouse_Exterior。皆為透明 Sprite Single、Bilinear、無壓縮與自訂接地 Pivot。土堆 750 PPU、公告牌 1000 PPU、糧倉 330 PPU；依原始像素與角色世界比例設定。糧倉外部的主角與獨立道具按腳部位置排序，牆體、貨堆、告示牌、路牌與背景的大型障礙有獨立碰撞。糧倉新圖已含關門，原 ClosedDoor_Visual 的 SpriteRenderer 已停用。視覺、互動點、碰撞體各自保留。
- `Tools > Debug > Start Stage 5` 選擇後按 Play，使用隔離的記憶體旗標。`Assets/Editor/TruthInvestigationSetup.cs` 建置場景，`Assets/Editor/TruthInvestigationValidation.cs` 以隔離的 Play Mode 驗收從第四階段安全區交接、F 對話、切場、告示優先的調查順序、返回後保留進度及安全結尾。驗收以測試定位與模擬按鍵完成，包含帶路移動、等待、續跑及抵達後調查。手動步行、途中離開後續走，以及另一種糧倉調查順序仍待確認。
- 角色動畫圖集位於 `Assets/Art/RedDust/CharacterAnimation/`。主角共用控制器仍用原 Player_Idle／Player_Run Clip；室內父母、兩個城市住處的坐姿父親各用原姿態的循環 Clip。集合、農地、聚落及糧倉的居民和市場攤販用場景序列化的 `Assets/CS/NpcIdleBreathing.cs` 與各自影格。
- 非軍人 Idle 的 Sprite 影格保留原 GUID／fileID，呼吸位移由骨盆以上漸進傳遞至肩與頭；原接地 Pivot、根物件及 Collider 保留。城市住處和市場沿用背景上的局部覆圖，場景保存覆圖位置。
- `ForestEdgeClearing/TruthInvestigationWorld` 保存 `Porter_Visual`（`Assets/CS/ForestPorterGuide.cs`、Lumberjack_Animator、既有腳部 Collider）與 `PorterGuideRoute/Waypoint_01…04`。F 開始帶路，沿既有 GameFlag 保存開始、路點及抵達。抵達後才播放證詞，原無名土堆仍需 F 調查；已聽證詞的舊進度視為已抵達。 林邊另有 `FatherMoundInteraction`／`MotherMoundInteraction`，各自保存 `TRUTH_*_MOUND_EXAMINED`；墓前主線 HUD 留空；新增短暫淡出的同款小提示，第一座提醒附近另一座，第二座提示可停留或自選 F 離開林邊，`TRUTH_PARENTS_CONFIRMED` 在出口獨白結束後才寫入（舊存檔原旗標仍有效）。

## 糧倉與反抗／最終結局

- `Assets/CS/WarehouseRevoltController.cs` 透過 NewHomeSceneController／NewHomeTravelController 在淡入前接管場景，沿用 F 互動、Dialogue、Quest HUD、GameFlag／GameBroadcast 和 FadePanel。
- 第五段大門及告示兩項調查完成後，原結尾對話接至 GrainWarehouseExterior 的清晨觀察、搬運工、等候裝貨及木箱固定倉門。GrainWarehouseInterior 查完糧袋及轉運文件後，才能返回讓居民親眼確認，接著出示證據並播放反抗事件。對峙進度逐頁記錄。首次鎮壓後恢復控制，沿用貨堆旁的搬運工互動，設定 REVOLT_PORTER_REASSURED 後續播拒運、守衛分歧與撤離。完成事後頁才設定 REVOLT_RESOLVED，再由 New Home 進入 ManagementOfficeInterior 操作收音機。
- 新 Scene `Assets/Scenes/GrainWarehouseInterior.unity` 已加入全域 Scene List。其他三個場景使用預先保存的 WarehouseRevoltWorld，與前段物件分開。進度使用 `REVOLT_` 旗標。返場後兩項證據齊備時關閉入口提示，HUD 改指告示牌南側紅衣居民；WitnessInteraction 綁定既有 Witness 正面圖，與搬運工 Portrait 分開。裝運開始後，MoveDoorCrateInteraction 記錄 REVOLT_CRATE_MOVED，才開放 BraceDoorInteraction。居民看見糧食後可在倉門確認出示轉運文件，再接續原過場。
- `Assets/Story/WarehouseRevolt.asset` 由既有 IllustratedStoryPlayer 分段播放十一張正式插畫（`Assets/Art/RedDust/Stage6/Final_*.png`）。糧倉外景的開門版本、裝運麻袋及收音機仍沿用可替換的 `TEMP_` 素材。`Assets/Editor/WarehouseRevoltUpgrade.cs` 更新既有兩個糧倉場景，並將插畫綁定至同一資料資產。轉運文件沿用 `Assets/Art/RedDust/Office/TransferDetail.asset`。
- **糧倉室內**：`WarehouseRoom` 使用 `Assets/Art/RedDust/Stage6/WarehouseInteriorShell.png` 作為無家具底圖。`GrainStorage` 的兩組糧袋、`ShippingRecords` 的桌與木架使用 `Assets/Art/RedDust/Stage6/WarehouseInteriorProps.png` 的獨立 Sprite。桌面的登記簿、轉運表與文件束共用工作桌 Sprite。木箱與待搬糧袋沿用舊素材。所有家具具備固定腳印 Collider、接地陰影及 WorldYSort，`GrainInteraction` 與 `PapersInteraction` 位於對應物件前方，沿用原互動與進度。
- 快速測試為 Tools → Debug → Start Stage 6，選擇後按 Play，沿用既有 Editor 記憶體旗標隔離。第四段閉幕略過 TitleGroup、保留淡黑與完成事件；第五段移除階段編號並在淡黑後銜接糧倉任務。

## 城市碰撞、道具與出入口

- 學校、市場、Home_Day1／Day2 與 Street_Day2 的 `EnvironmentColliders` 保存桌椅、櫃檯、家具與路障的地面佔位。城市六場景以玩家 Prefab 的 Scene override 設定足部碰撞與 Continuous；市場互動 Trigger 延伸到櫃檯前走道。
- `SceneDoorTrigger` 使用原本的門 ID，新增 Scene 內的 `arrivalAnchor`。`NewGameBootstrap.sceneLoaded` 先保存目標門 ID、定位、再淡入。城市沿用 `ChapterEndingController` 的全螢幕黑幕；查不到門 ID 時仍由該目的場景的劇情控制器消費專屬出生點。聚落、農地、林邊、管理所、糧倉各自持有入口或返程 Transform。 城市家門返回錨點以腳底對齊台階／門內地板。
- Home_Day1／Day2 的原客廳圖靜止；`Father_Seated_Breathing_Overlay` 共用 `Assets/Art/RedDust/CharacterAnimation/Father_Seated_Breathing.mat`，只顯示父親衣領、衣服、報紙內側的微幅呼吸。舊 `Father_Seated_Idle_Art` 仍停用，原圖保留。

- `市場` 用 `EnvironmentColliders` 保存攤位、立牌、桶和貨箱的地面佔位；`MarketCanopyOcclusion` 只重畫原背景上的棚布，以遮住從下方經過的角色。

## New Home 至第五階段的實體碰撞

- New Home、New Home Assembly、Cultivation Area、ForestEdgeClearing、GrainWarehouseExterior 的獨立建築、物件與主要背景障礙使用場景保存的 Solid Collider2D。道路、田地、地板、已清理土壤與 UI 仍屬可通行或純顯示。農務的清理前障礙碰撞隨原物件啟閉。
- New Home Assembly 的 `AssemblyPhysicalProps` 由 `Assets/Editor/SettlementCollisionBake.cs` 轉存，`LaborDayLayout.savedSettlement` 仍依原進度切換集合居民、工作隊與警衛。舊預覽留作未烘焙場景的相容路徑。New Home Interior、New Home Morning 與 ManagementOfficeInterior 沿用原床、牆、辦公桌、文件櫃與木箱配置。
- 本輪核對 8 場景的本地序列化引用與主要互動點外側的幾何空間。編輯器成功保存集合廣場 19 個角色／路牌碰撞。後續將屋牆、床架與其他獨立實體道具的 WorldYSort 對齊碰撞前緣，兩個住處室內補上門柱碰撞並保留中間出口。`Assets/Editor/PhysicalForegroundValidation.cs` 已在隔離 Play Mode 模擬按 W，確認 New Home 屋牆及 New Home Morning 床架阻擋移動，且主角在前緣的繪製順序正確。其餘物件仍待逐一實走。

## 全螢幕轉場與圖文底色

- 12 個場景的 `EndingCanvas/FadePanel` 或 `CutsceneCanvas/FadePanel` 由 `ChapterEndingController.fadePanel` 引用。黑幕是 root Screen Space Overlay 下的純黑 Image＋CanvasGroup，四邊 Stretch、零偏移、Scale 1；維持各 Canvas 原本的排序與縮放。
- Morning、GrainWarehouseExterior、GrainWarehouseInterior 的 IllustratedStory Canvas 底下有全螢幕 `StoryBlackBackdrop` 和 `PageContent`。整個 Canvas 負責進出淡入淡出；換頁只淡化內容，保留黑底及插畫原比例。
- `WarehouseRevoltController` 在已進入第六階段的糧倉室內及收音機場景載入首幀保持黑幕，等現有世界狀態、出生點與 HUD 準備完成才淡入。普通管理所調查仍沿用原開場配置。

## 維護方式
新增／改名 Scene、Controller、重要 Prefab、引用關係或重要實作方式改變時（例如 Runtime 配置改成 Scene／Prefab 永久配置、互動判斷或保存機制改變），只更新受影響段落。先依本索引縮小目錄，再查檔名、GUID、Component 與必要程式；查不到寫「待確認／未找到」。不要抄完整程式、劇情或每日工作紀錄，不因更新索引而重新全專案掃描。


## 對話頭像與圖文角色

- 共用正面頭像在 `Assets/Art/RedDust/DialoguePortraits/`。一般對話沿用 `DialogueTextController` 與場景／Story 資料中的 Sprite 引用；第五、第六階段的即時文字由各 Controller 的 playerPortrait／porterPortrait 指定。管理所公告、廣播與旁白依原設計使用空頭像。New Home 的抵達插畫與軍人肖像用不同 Image，保留完工過場的原插畫。
- `IllustratedStory.Page.linePortraits` 依頁內台詞序號對應 Sprite，`IllustratedStoryPlayer` 於既有字幕區按需顯示、換行清空；New Home Morning 與兩個糧倉 Scene 的固定 Image 已保存。第六階段第 5、6 頁五句居民台詞沒有明確人物與畫面對照，待確認後補指派。
