# 《鬼島的零年》AI 協作規範

- 用中文溝通。本作是借鏡《弒父：柬埔寨女孩的回憶》的互動敘事遊戲，以任務參與故事；一般技術任務不需重新研究原作；只有修改劇情時，才依需要查詢相關企劃與原作資料，不將推測寫成既定劇情。
- 先讀 `docs/UNITY_PROJECT_MAP.md` 的相關區段；先以檔名、符號、GUID／引用縮小範圍，再讀必要內容。索引不符時才擴大搜尋。排除 `Library/`、`Temp/`、`Logs/`、`Obj/`、`.git/` 等快取與產物，除非本輪診斷確實需要。
- 只修改本輪指定的 Scene、Prefab、Script 與必要依賴；保留已有人工修改，不做無關重構、格式化或資料清除。不擅自更改劇情、任務順序、場景名稱、建置設定或生成素材。
- **Editor-first**：固定 GameObject、NPC、互動點、Collider、Sprite、UI、Prefab 應永久儲存在 Scene／Prefab，Edit Mode Inspector 可編輯。不得以 Runtime `AddComponent`／`new GameObject` 取代固定配置；真正動態需求可例外，須說明理由並優先使用 Prefab。
- 既有 Runtime 系統若不符合 Editor-first，只記錄待改善；不得因規範而擅自重構，須有本輪明確授權才處理。
- 可用 Editor Script 批次配置，但須保存結果、避免重複元件及破壞序列化引用。Editor 初始化／安裝工具須有重複執行保護：先檢查既有物件與配置，已初始化則跳過或只補缺項，不得覆寫既有 Scene／Prefab 或人工修改。
- 優先擴充既有 Quest、Dialogue、Broadcast、LaborDay、Scene Load 系統，不另建平行管理系統。保持新版 Input System 相容。
- 修改前確認物件、Prefab override、引用、Trigger／Solid Collider、Sorting 與任務依賴；視覺替換不得破壞互動。已取消的功能不得擅自恢復。
- 保留必要的編譯、互動、場景切換與新增 Console Error 檢查；依任務縮小驗證範圍，不為省額度略過必要測試，也不重複無關測試。回報統一區分「靜態查證」（檔案與引用）、「模擬測試」（腳本／模擬輸入）、「Play Mode 人工驗證」（實際操作）；分別註明範圍與結果，未測試不得回報通過，前兩者不能取代人工驗收。
- 回報實際變更、保存位置、測試方式與未驗證項目。新增 Scene、Controller、重要 Prefab、引用改變或重要實作方式改變時，只更新索引受影響部分，不維護冗長工作日誌。
- 完成驗收後記錄範圍內外的具體觀察，區分已確認問題、潛在風險及設計建議。註明證據、玩家影響、成本與優先度；只修本輪授權範圍及必要回歸，其餘列入後續。沒有充分證據時如實說明。
