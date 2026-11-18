# 數週後——逐漸安定的新家

本輪只實作三頁圖文，沒有父母質疑配給的下一事件。以下路徑相對 Unity 專案根目錄。

## 使用與接點
- `Assets/Scenes/New Home Morning.unity`：固定 `IllustratedStoryCanvas/Illustration`、`NarrationPanel/Narration`、`ContinueHint`。
- `LaborDayController.EndDay`（領取配給、返家並在原床邊休息對話後）淡出，呼叫固定 IllustratedStoryPlayer。
- `Assets/CS/IllustratedStory.cs`：ScriptableObject，storyId 與 pages（Sprite、旁白）。資料為 `Assets/Story/WeeksLaterHome.asset`。新增其他圖文可建立另一份資料，不改播放程式；呼叫 Play 並由呼叫者保存頁數／完成狀態與鎖住世界互動。
- `Assets/CS/IllustratedStoryPlayer.cs`：序列播放、簡單淡入淡出、新 Input System F、開場與結束等待放鍵、重複播放保護、移動與物理狀態保存／恢復、停用清理。固定 UI 不在 Runtime 建立。
- `LaborDayProgress.WeeksLaterPage/WeeksLaterCompleted` 與其餘 LaborDay 旗標一樣僅在本次執行跨 Scene 保存；重新啟動不保存，沒有更動既有 NewGameBootstrap／PlayerPrefs 清除政策。
- 未讀完重載 Morning 從已顯示頁面續讀；讀完重載不重播。最後一頁 F 後淡回 Morning、可移動、舊休息／出門互動停止，顯示「本階段結束｜下一段劇情尚未製作」。不載入新 Scene、不重新開始勞動日。
- 下一階段接口：`IllustratedStoryPlayer.onCompleted` UnityEvent，及 LaborDayController 的 `weeksLaterCompletedBroadcast`（預設 `WEEKS_LATER_HOME_DONE`）。後續可接一種方式，避免雙重啟動。以 WeeksLaterCompleted 處理重載後狀態；廣播本身不是持久任務系統。

## UI／美術
- 來源：Morning 原 DialogueTextController 的 contentText、breathingText、dialogueRoot Image。NewHomeUI 字型／材質、白色字、32 字旁白、24 字提示、原行距；面板 RGBA(.04,.04,.03,.94)。原對話仍用 Space，新增圖文依需求用 F。
- 16:9 全幅插畫、下方 25% 旁白、無新按鈕或華麗裝飾。CanvasScaler 1920×1080／Match .5，圖片 preserveAspect。
- 三張正式生成插畫：`Assets/Art/RedDust/Story/WeeksLater_1.png`、`WeeksLater_2.png`、`WeeksLater_3.png`。1672×941；Sprite Single、PPU100、Bilinear、無壓縮、無 mipmap、最大2048。非占位素材；由內建 imagegen 生成，沒有使用網路圖片。參考 `Assets/image/New house.png` 的人物衣著、簡陋房屋與像素插畫風格。

## Editor 工具
- `Assets/Editor/WeeksLaterStorySetup.cs`：Tools/RedDust/Story/Install Weeks Later Home。Edit Mode／未存檔保護，既有圖文 UI 與資料不覆寫，標記過的匯入設定不覆寫。不呼叫農地初始化。
- `Assets/Editor/WeeksLaterStoryValidation.cs`：局部模擬、從休息預覽、三解析度離屏渲染。測試工具會設定「勞動已完成」測試前提，不能當成完整農務驗收；Play 前備份 PlayerPrefs，結束後還原。工具不存模擬進度進 Scene。

## 素材提示詞（內建 imagegen）
共同參考：New house.png（只作風格、角色與住所連續性參考，不是編輯原圖）。

1. Use case: illustration-story. Generate ONE wide 16:9 full-frame original story illustration for an existing historical narrative game. Reference image is STYLE AND CHARACTER/HUT CONTINUITY reference: retain same pixel-dithered painterly historical illustration, muted grey browns ochre olive greens, same modest bamboo/thatch patched hut, same boy short black hair pale shirt dark shorts, father short black hair tan shirt grey trousers, mother dark hair bun muted brown floral blouse and dark long skirt. Scene: several weeks later, poor fictional 1970s Taiwan rural labor settlement. Father repairs a small section of the hut wall with bamboo, mother sorts a few worn household items in a basket by the doorway, young son helps carrying kindling. Three family members only, humble life, gentle fragile hope, no prosperity, no modern objects, no writing, no captions/UI, no watermark. Keep all faces and key activity above bottom 25% for existing narration overlay; full environmental ground visible. Image reference is not an edit target; create new composition.
2. Use case: illustration-story. One wide 16:9 original full frame game cutscene illustration. Reference image for same pixel-dithered painterly historic aesthetic and protagonist continuity, not edit target. Fictional rural Taiwan 1970s poor organized labor settlement. Same short black-haired boy in worn pale grey shirt dark shorts working earth with a simple hoe among several tired adult villagers in faded tan grey olive clothes, three long furrows of earth. In background one distant olive-uniform helmeted supervisor watches. Repeated hard labor, subdued weariness yet fragile hope, no violence, no rich harvest, no contemporary items, no text/UI/watermark. Muted grey-brown ochre dark olive palette matching reference. Slightly cooler overcast early morning than reference. Main action above bottom 25% to allow narration overlay.
3. Use case: illustration-story. One wide 16:9 original full frame historical game cutscene illustration. Reference images style and family continuity, not edit targets. Same mother black hair bun muted brown floral blouse dark long skirt, father short black hair tan shirt grey trousers; optionally their short black-haired boy pale shirt dark shorts sitting quietly beside. Inside their very poor bamboo/thatch hut in fictional rural Taiwan 1970s. Mother looks down at very scant handful of rice ration in a worn bowl; a nearly empty small grain sack and empty bowls on a humble low wooden surface. Father stands alongside silently concerned, no melodramatic gestures. Muted grey browns ochre dark olive painterly pixel-dithered style matching reference. Cooler dim light, oppression and hunger uncertainty, no explanation or conspiracy evidence, no violence, no modern furniture, no writing/captions/UI/watermark. Place faces/hands/bowl in upper 70% to remain unobstructed by narration panel.
   第三頁以第一頁與 New house.png 為參考。另做一次局部修正：Edit only the large sack at the right side of the table. It currently looks full; replace it with a very small flat collapsed empty cloth sack, clearly no stored grain or large heap, leaving the table mostly bare. Preserve everything else exactly: family identities, faces, clothing, the few grains in mother's nearly empty bowl, empty bowls, poor hut, pixel-dithered art, framing, lighting. No text.

## 本輪檔案與驗證（2026-10-25）
- 新增：IllustratedStory.cs、IllustratedStoryPlayer.cs、WeeksLaterStorySetup.cs、WeeksLaterStoryValidation.cs、WeeksLaterHome.asset、三張 WeeksLater PNG 與相應 .meta／資料夾 .meta、本文件。
- 修改：Assets/CS/LaborDayController.cs（EndDay 接點、重載續讀與完成終點）、Assets/CS/LaborDayProgress.cs（兩個 session 欄位及 Reset）、Assets/Scenes/New Home Morning.unity、docs/UNITY_PROJECT_MAP.md。未修改 Prefab、其他 Scene、農務流程、玩家控制器或建置設定。
- 靜態查證：Morning 原有所有 Scene blocks 保留；只修改 LaborDayController 配置並新增根 Canvas。原 Transform 的 Position/Rotation/Scale/Parent 保持不變；其他四個相關 Scene 與 CultivationWorkSite 雜湊一致。三頁旁白、圖片 GUID、.meta、固定 UI 引用已確認。
- 模擬測試：Unity Play Mode 使用勞動完成測試前提，走原床邊 F／休息對話進 EndDay；三頁順序、開場與按住 F 不跳頁、重複要求拒絕、移動／物理鎖定與恢復、第二頁重載續讀、完成事件只一次、完成後重載不重播通過。未重跑清理／翻土／播種／配給全程。
- Editor 渲染：1920×1080、1600×900、1280×720 的實際 UGUI 離屏圖片、文字溢位與精確中文字形檢查通過；檢視最小解析度畫面。不是三解析度人工遊玩。
- Play Mode 實際鍵盤操作（AI 操作）：從已設定的返家完成測試前提按 F 休息、Space 結束原對話、F 閱讀三頁，實際畫面與正式旁白一致；最後淡回安全端點，按 A 可移動。不是使用者本人完整人工驗收／首次體驗測試。
- 未見新增編譯錯誤或圖文／勞動日腳本例外。現有 Unity AI 套件訂閱與 ScriptableSingleton 錯誤仍可出現；不能宣稱 Console 完全零錯誤。完整主線回歸、建置、使用者對30～45秒閱讀節奏及三解析度實際遊玩仍待確認。
- 已退出 Play Mode；測試前 PlayerPrefs 已備份並於完成後還原。不要把測試 fixture 當成玩家實際完成勞動的存檔。
