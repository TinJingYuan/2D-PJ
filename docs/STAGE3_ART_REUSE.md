# 第三階段美術重用：盤點與待執行配置

更新：2026-10-30。**本輪尚未完成場景配置及 Play Mode 驗收。**

## 已完成靜態／Editor 盤點

已透過 `Stage3ArtAudit` 讀取 New Home、New Home Interior、New Home Morning、New Home Assembly、Cultivation Area 五個 Scene；沒有保存 Scene。原始盤點輸出暫存於 `/private/tmp/reddust-stage3-polish/art-audit.txt`。

- Unity 6000.5.10f1；這五個 Scene 沒有 Grid／Tilemap，無 Cell Size 可沿用。室外使用 `Assets/image/new home.png` 背景 Sprite，PPU100，顯示約17.8×10世界單位。
- 小明：`Assets/prefab/主角.prefab`、`Assets/image/站著2.0.png#站著2.0_0`。原圖2048×2048，Sprite rect127×371、PPU100、中心 Pivot，Scene scale .2，顯示高度 .742。Animator `Assets/Animation/主角.controller`。不修改共用 Prefab／動畫。
- 前方居民：`Assets/image/群眾正面.png`，1536×1024，RGBA，有真實 Alpha；現有農地已使用其獨立 Sprite。計畫另外建立兩個較緊的 Sprite 切片資產，仍引用原 Texture，不改原圖／Importer／GUID。PPU100、Bottom Center、等比縮放至1.15世界單位，與現有居民高度一致。
- 軍人：`Assets/image/Soldier_Portrait.png#Soldier_Portrait`，原圖1024×1536，rect710×1380，PPU650，中心 Pivot。現有農地顯示高度1.15。管理員與固定守衛沿用同一既有資產，各自等比縮放，不改共用素材。
- 住處：`Assets/Art/RedDust/Props/Residence_Hut.png`，1536×1024，PPU100，Pivot(900,274)。New Home 的 `Residence_Hut_Art` scale約.2474，顯示3.8×2.53。管理所計畫重用同圖、加既有木牌與入口管制設施，不生成另一種畫風建築。
- 材質沿用既有 Sprite-Lit-Default；既有灰褐、土黃、暗綠色與輪廓線維持。WorldYSort 以地面接點決定前後，Ground 用於道路。
- 正式床與門已存在：`Assets/Art/RedDust/Props/NewHome_Bed.png`、`NewHome_Doorway.png`。不改室內家具、調查點、父母與門口切換。

## 10～12 號角色決策

本輪沒有找到使用者所述01～12概念總覽圖的實際檔案，也沒有匯入它；未將10～12視為正式資產。

- 10目擊者：預備使用既有群眾正面第二名成人；鄰居使用第一名。
- 11管理員：預備沿用既有 Soldier_Portrait。
- 12守衛：預備沿用既有 Soldier_Portrait，固定站位與腳部碰撞，沒有巡邏 AI。
- 以上仍待執行 Editor 工具保存，**目前場景中的舊三名角色尚未被替換**。

## 01～09 號處理決策（尚未保存）

- 01道路：以既有 `Assets/LaborDayAssets/Clearing/Clearing_Soil_A.png`、`Clearing_Soil_B.png` 的不規則透明地面連續鋪設泥土T字岔路；因五場景沒有Tilemap，不擅自建立新的地形系統。
- 02管理所：重用 Residence_Hut；以公告與管制入口區分用途。仍待實際畫面確認是否足以辨認管理所，不能預先判定美術通過。
- 03公告欄：從 `Residence_Plot_Marker.png` 的既有木牌建立獨立 Sprite 切片，文字使用 TMP。
- 04管制入口、08圍籬：從 `Signs/Direction_Sign.png` 的木柱與木板建立切片；保存獨立 Solid Collider，F互動沿用既有距離選點。
- 05路牌：重用 Direction_Sign，沒有生成新圖。
- 06水桶：從 Construction_Wood_Dropoff 的既有水桶建立切片。
- 07家庭細節：本輪不增加，沒有已確認合適的獨立鞋／衣物素材；床門已能支援調查。
- 09地面裝飾：保留原背景及現有素材，不匯入概念圖。

## 已寫入程式，但未執行的配置

- `Assets/Editor/Stage3VisualPolishSetup.cs`：Tools/RedDust/Story/Apply Stage 3 Visual Polish。髒場景保護；已有 Stage3Environment 則跳過；不呼叫原始 Installer。只預備保存 New Home、ParentsMissing.asset 及六個既有Texture切片資產。
- `ParentsMissingController.cs`／`ParentsMissingStory.cs`：在既有故事adapter追加公告與守衛動作、可選的 requireOfficeEntrance、OFFICE_GATE旗標。未啟用該資料選項前，保留原本紀錄線索端點；不新增平行任務系統。
- `ParentsMissingValidation.cs`：更新為新配置的驗證預期，包含提前詢問守衛不推進、公告、入口碰撞與旗標重載。必須完成新配置後才可執行；本輪尚未執行，也不能引用前次舊端點的PASS作本輪成果。

## 阻礙與驗收狀態

Unity 視窗控制目前回報 noWindowsAvailable／timeoutReached；已請使用者解鎖並保持 Unity 開啟。未繞過鎖定，也未用未檢查的 Scene YAML 替代 Editor 配置。

- 本輪五個 Scene 的內容雜湊仍與修改前相同。
- 尚未確認新工具在 Unity 編譯；尚未保存 Sprite 切片、道路、管理所、公告或守衛。
- 尚未完成三區 Game View 截圖、F實際鍵盤操作、碰撞、解析度與 Console 新 Error 檢查。
- PlayerPrefs 已備份；本輪尚未進入 Play Mode，未改測試進度。

接續：解鎖 → 編譯與執行一次本輪工具 → 檢查 Scene/Game View → 必要視覺微調 → 局部模擬與實際鍵盤F驗收 → 截圖與更新本文件狀態。
