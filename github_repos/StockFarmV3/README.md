# Stock Farm V3

A 2D top-down farming game (Stardew Valley inspired) built in **Unity 6 (6000.4.x)** with the **URP 2D** renderer. The twist: crop sale prices behave like a **stock market** — they fluctuate every day with per-crop volatility, so deciding *when* to sell is part of the game.

> All art is **procedurally generated placeholder art** (coloured shapes) so the project is fully playable with zero imported assets. Search the code for `CUSTOM ART HOOK` to see exactly where to drop in real pixel art.

---

## ▶️ How to run

1. Open the project in **Unity 6000.4.10f1** (or newer 6000.4.x).
2. Open `Assets/Scenes/SampleScene.unity`.
3. Press **Play**.

That's it. A `GameBootstrap` object is already placed in the scene; on Play it builds the camera, farm grid, player, UI and economy at runtime. No manual wiring or prefab setup is required.

> If you ever start from an empty scene, just create an empty GameObject and add the **`GameBootstrap`** component — it bootstraps everything.

### Controls

| Action | Keys |
| --- | --- |
| Move | `W A S D` / Arrow keys |
| Use current tool on tile in front | `Space`, `E`, or Left-Click |
| Select tool | `1` Hoe · `2` Watering Can · `3` Seeds · `4` Scythe · `5` Hand |
| Cycle seed type (while on Seeds) | `Tab` (or press `3` again) |
| Open / close Shop & Market | `Q` |
| Sleep → advance to next day | `Enter` or `Z` |
| Quick Save / Quick Load | `F5` / `F9` |

### The core loop

1. **Hoe** grass → tilled soil.
2. **Seeds**: plant a seed on tilled soil (you start with some Wheat & Potato seeds).
3. **Watering Can**: water the crop. Crops only grow on days they were watered.
4. **Sleep** (`Enter`) to advance the day — watered crops grow one step and **market prices update**.
5. Repeat until a crop is mature, then **Scythe** to harvest.
6. Open the **Shop** (`Q`) to sell crops at the current market price and buy more seeds.
7. Watch the price charts and **sell high**.

---

## 🧱 Architecture

Every major system lives in its own script under `Assets/Scripts/StockFarm/`, grouped by domain. MonoBehaviours are created/wired at runtime by `GameBootstrap`; pure-C# systems are owned by `GameWorld`.

```
Assets/Scripts/StockFarm/
├── Core/
│   ├── Enums.cs            # TileState, ToolType, FacingDirection, ItemCategory
│   ├── GameBootstrap.cs    # ⭐ single entry point — builds the whole game at runtime
│   └── GameWorld.cs        # central hub / GameManager — orchestrates the loop
├── Player/
│   └── PlayerController.cs # WASD movement, 4-dir facing/anim, tool use, interaction
├── Farm/
│   ├── FarmGrid.cs         # builds the tile grid + collision boundary + obstacles
│   └── FarmTile.cs         # per-tile state machine (till/plant/water/harvest) + visuals
├── Crops/
│   ├── CropDefinition.cs   # static design data for a crop type
│   ├── CropDatabase.cs     # registry of all crops (Wheat, Potato, Tomato, Corn)
│   └── CropInstance.cs     # runtime growth state of a planted crop
├── Tools/
│   └── ToolManager.cs      # current tool + selected seed, hotkey switching
├── Inventory/
│   └── InventorySystem.cs  # stackable seeds/crops + money, with change events
├── Economy/
│   └── MarketSystem.cs     # stock-market price simulation + price history
├── Time/
│   └── TimeManager.cs      # day counter, day/night clock + overlay, sleep mechanic
├── Save/
│   ├── SaveData.cs         # serializable snapshot types
│   └── SaveSystem.cs       # JSON save/load to persistentDataPath
├── UI/
│   └── GameUI.cs           # HUD, inventory, shop window, price charts (IMGUI)
└── Art/
    └── PlaceholderArt.cs   # procedural sprites + shared unlit material
```

### How the systems connect

- **`GameBootstrap`** (in the scene) runs first (`[DefaultExecutionOrder(-100)]`), creates all objects, then calls `GameWorld.Setup(...)`.
- **`GameWorld`** owns the pure-C# systems (`CropDatabase`, `InventorySystem`, `MarketSystem`, `ToolManager`, `SaveSystem`) and references the MonoBehaviours (`FarmGrid`, `TimeManager`, `PlayerController`, `GameUI`). It implements tool actions, the shop, the day-change handler and save/load.
- **`PlayerController`** reads input and asks `GameWorld.UseToolOnTargetTile()` to act on the tile it faces.
- **`TimeManager`** raises `OnNewDay`; `GameWorld` grows every `FarmTile` and calls `MarketSystem.AdvanceDay()`.
- **`GameUI`** is event-driven and reads live state every frame via IMGUI.

---

## 📈 The stock-market economy

Each crop has a `basePrice` and a `volatility` (0–1). Every new day, `MarketSystem` performs a **random walk** on each crop's price:

```
newPrice = price * (1 + randomShock·volatility + meanReversionToward(basePrice))
```

- **Wheat** — cheap, fast, very stable (blue-chip).
- **Potato** — medium price, low volatility.
- **Tomato** — pricier, medium volatility.
- **Corn** — expensive, slow, *highly* volatile (penny-stock swings).

Prices are mean-reverting and clamped to a band around the base price, so they swing but never collapse to zero or explode. **Seeds are always bought at a fixed price**; only harvested crops sell at the fluctuating market price. The Shop window shows the live price, the daily % change, and a per-crop price-history line chart.

---

## 🎨 Replacing the placeholder art

Search the codebase for **`CUSTOM ART HOOK`**. The main spots:

- `Art/PlaceholderArt.cs` — every sprite is generated here. Swap each getter (`GrassTile`, `GetCropSprite`, `GetPlayerSprite`, …) to return your imported pixel-art `Sprite` instead. Keep the method signatures identical and the rest of the game works unchanged.
- `Crops/CropDefinition.cs` — the `seedColor/youngColor/matureColor` fields are placeholders; map your per-stage crop frames by crop `id`.
- `UI/GameUI.cs` — IMGUI UI is intentionally simple; rebuild with uGUI/UI Toolkit for production. The `GameWorld` API it calls (`BuySeed`, `SellCrop`, …) stays the same.

For proper character animation, replace `GetPlayerSprite` with an `Animator` + sprite sheets.

---

## ➕ Extending

- **Add a crop:** add one `Register(new CropDefinition(...))` line in `CropDatabase.BuildDefaultCrops()`. It automatically appears in seeds, the market, the shop and charts.
- **Add a tool:** add a value to `ToolType`, a hotkey in `PlayerController.ReadToolHotkeys()`, and a case in `GameWorld.UseToolOnTargetTile()`.
- **Tune difficulty:** edit `GameBootstrap` fields (grid size, starting money, `secondsPerDay`) in the Inspector, or crop costs/volatility in `CropDatabase`.

---

## 📝 Notes

- **Input:** the project's *Active Input Handling* is set to **Both** so the gameplay code (legacy `Input`) and the installed Input System package coexist.
- **Lighting:** sprites use an explicit unlit `Sprites/Default` material so they render at full colour under the URP 2D renderer even without a 2D light in the scene.
- **Saves:** written to `Application.persistentDataPath/stockfarm_save.json`.
- The original prototype scripts (`IsometricZ.cs`, `PlotManager.cs`) are left untouched; the new game is fully self-contained under `Assets/Scripts/StockFarm/`.
