# 鬼島的零年

《鬼島的零年》是 2D 俯視 3/4 視角互動敘事遊戲。玩家透過探索、對話、蒐集材料與勞動任務參與小明的故事。故事借鏡《弒父：柬埔寨女孩的回憶》，世界觀與情節為重新創作；初稿以架空 1970 年代台灣為設定方向，詳細設定以企劃為準。

## 遊戲定位
- 以主線任務、場景探索、人物對話及環境互動推進故事。
- 美術方向為低飽和灰褐、土黃、暗橄欖綠的復古像素風。
- 目前內容涵蓋城市生活、遷徙、搭建臨時住所，以及集合、勞動與配給。

## 技術環境
文件內的檔案路徑皆相對於 Unity 專案根目錄（包含 `Assets/`、`Packages/`、`ProjectSettings/` 的目錄）。

依專案檔案核對（2026-10-23）：
- Unity **6000.5.10f1**，revision `3bd4f66ad299`；版本來源：`ProjectSettings/ProjectVersion.txt`。
- C#、2D Physics、URP `17.5.0`、UGUI `2.5.0`／TextMeshPro、Cinemachine `3.1.7`。
- Input System `1.20.0`；`activeInputHandler: 2`（Both）。玩家移動使用新版 Input System 與 Rigidbody2D 速度；不能因此認定所有互動都支援手把。
- 套件版本來源：`Packages/manifest.json`。Player Settings 的 productName 目前仍是 `2D PJ`。
- 兩份 macOS Build Profile 都沿用全域 Scene List；目前 Editor 選用哪份 Profile 未查證。

## 目前開發入口
| 範圍 | 實際 Scene 名稱 | 內容 |
| --- | --- | --- |
| 城市 | 學校、Street_Day1、市場、Home_Day1 | 物品拾取、市集任務、返家對話 |
| 遷徙 | Home_Day2、Street_Day2 | 出門引導、士兵互動及遷徙過場 |
| 臨時住所 | New Home、New Home Interior | 三處木材、交付建屋、室內互動與休息 |
| 勞動日 | New Home Morning、New Home Assembly、Cultivation Area | 集合、清理 4 處、翻土 6 段、播種 6 處、回報、配給與返回 |
| 管理所調查 | New Home、ManagementOfficeInterior | 第四階段室外潛行、文件調查與逃離（已配置，待人工驗收） |
| 消失的真相 | New Home、ForestEdgeClearing、GrainWarehouseExterior | 搬運工證言、林邊調查、糧倉外部調查 |
| 糧倉與反抗 | GrainWarehouseExterior、GrainWarehouseInterior、New Home、ManagementOfficeInterior | 清晨裝運、固定倉門、糧倉調查、居民作證、十一頁圖文與收音機結局 |

上述為已存在的配置／程式範圍，僅屬靜態查證，並非 Play Mode 人工驗證或完成驗收。8～12 分鐘遊玩時長尚未確認；正式美術與部分 Editor-first 配置仍待完善。精確路徑、依賴、已知限制請見 [專案索引](docs/UNITY_PROJECT_MAP.md)。

## 開發方式
1. 以 Unity Hub 開啟包含 `Assets/`、`Packages/`、`ProjectSettings/` 的本專案根目錄。
2. 先閱讀 [AGENTS.md](AGENTS.md)，依 [專案索引](docs/UNITY_PROJECT_MAP.md) 定位相關場景與腳本。
3. 正式版由 `GameStart` 顯示「繼續遊戲」與「開始新遊戲」，正式故事仍從「學校」開始。全域清單為入口加 15 個遊戲場景。
4. 一般 Editor Play 與 `Tools > Debug > Start Stage 4/5/6` 使用隔離的測試進度。停止後重新按 Play 可重試；`Tools > Debug > Reset Test Progress` 也會取消已選擇的快速測試入口。
5. 只對本輪變更做必要驗證；分別標示「靜態查證」「模擬測試」「Play Mode 人工驗證」的範圍與結果，不以未測試功能作為完成驗收。

## 文件分工
- `README.md`：專案簡介、技術環境、開發入口。
- `AGENTS.md`：長期協作規範。
- `docs/UNITY_PROJECT_MAP.md`：查證過的資源與系統索引；新增或變動重要資源、引用或重要實作方式時，只更新受影響部分。

不在此保存完整劇情、程式碼或每日工作紀錄。
