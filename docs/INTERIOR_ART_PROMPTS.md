# 室內床與門素材生成規格

日期：2026-10-25。使用內建 imagegen；經使用者同意新增兩項素材。以下為實際提示詞。原始生成檔保留，專案使用副本。

## NewHome_Bed

輸出：`Assets/Art/RedDust/Props/NewHome_Bed.png`

Use case: stylized-concept. Asset type: single Unity 2D world sprite named NewHome_Bed. Create ONE isolated very simple low bamboo/rough timber sleeping platform for an impoverished family's temporary hut in a fictional 1970s labor settlement. Thin worn straw sleeping mat, small faded grey-brown folded blanket and one tiny flat cloth pillow, four short rough wooden legs. Modest handmade joinery, no modern mattress, no metal bedframe, no elaborate headboard, no decorations or surrounding furniture. Style reference: the supplied hut is ONLY a palette/texture reference, do not reproduce the building or background. Match low-saturation grey-brown, dusty ochre and dark olive painterly pixel art with clearly stepped crisp pixel edges, readable at small game scale. Camera: top-down three-quarter RPG view, long horizontal bed aligned left to right, see the top and front edge, modest depth, roughly 2:1 object width to height. Neutral soft light from upper left, small natural contact shadow directly under legs. Full object entirely visible with 8 percent clear padding. True transparent RGBA background, no colored backdrop, no checkerboard baked into image, no labels, no text, no grid, no additional objects.

## NewHome_Doorway

輸出：`Assets/Art/RedDust/Props/NewHome_Doorway.png`

Use case: stylized-concept. Asset type: single Unity 2D world sprite named NewHome_Doorway. Create ONE isolated humble open wooden doorway for the INSIDE south exit of an impoverished family's temporary hut in a fictional 1970s labor settlement. Two weathered rough timber posts, a short rope-lashed horizontal beam, a low wooden sill, and a few rough short threshold planks extending inward toward the viewer. The central passage must be genuinely transparent and completely open so the game character can walk through it; no black rectangle in opening, no door leaf blocking passage. No wall, roof, vegetation, stairs, yard or surrounding props. Reference hut is ONLY palette and material style reference. Low-saturation grey-brown dusty ochre dark olive painterly pixel art with stepped crisp edges, readable small game scale. Three-quarter top-down RPG perspective from inside looking at a south-facing exit; frame centered and approximately symmetric, see post tops and planked sill, near-frontal doorway at ground level. Soft light upper left, minimal contact shadow beneath posts. Full frame visible with 8 percent clear padding. True transparent RGBA background including through doorway, no black/brown background, no checkerboard baked in, no labels, no text, no extra objects.

## 匯入與配置

Sprite Single、PPU 100、Bilinear、無壓縮、Alpha Is Transparency。床 Pivot=(0.51832,0.47576)，門 Pivot=(0.51042,0.03418)；依可見圖像範圍設定比例。兩張 PNG 已檢查 Alpha，門洞中央 alpha=0。

場景：New Home Interior、New Home Morning。新增純視覺 InteriorFurniture；原休息、出口互動點及引用保留。床保留原世界碰撞佔地 2.208×1.17；門洞不加 Solid Collider。WorldYSort 依原床前緣與門檻接地點排序。

