using UnityEngine;

namespace StockFarm
{
    /// <summary>
    /// Central game hub (a lightweight GameManager). Owns every system and
    /// orchestrates the gameplay loop: tool use, the shop economy, the day
    /// cycle and save/load. Created and configured by <see cref="GameBootstrap"/>.
    ///
    /// Plain-C# systems (inventory, market, tools, crop db) are exposed as
    /// properties; MonoBehaviour systems (grid, time, player, UI) are wired in
    /// during <see cref="Setup"/>.
    /// </summary>
    public class GameWorld : MonoBehaviour
    {
        // ---- Systems ---------------------------------------------------
        public CropDatabase Crops { get; private set; }
        public PlaceholderArt Art { get; private set; }
        public InventorySystem Inventory { get; private set; }
        public MarketSystem Market { get; private set; }
        public ToolManager Tools { get; private set; }
        public SaveSystem Save { get; private set; }

        public FarmGrid Grid { get; private set; }
        public TimeManager Time { get; private set; }
        public PlayerController Player { get; private set; }
        public GameUI UI { get; private set; }

        // ---- State -----------------------------------------------------
        public bool ShopOpen { get; private set; }
        public bool IsPaused => ShopOpen;   // movement frozen while shop is up
        public int MarketSeed { get; private set; }

        private SpriteRenderer _ambientOverlay;
        private Camera _camera;

        // Latest gameplay message for the HUD ("Tilled soil", "Not enough money").
        public string StatusMessage { get; private set; } = "Welcome to Stock Farm!";
        private float _statusTimer;

        // ---- Setup -----------------------------------------------------
        public void Setup(FarmGrid grid, TimeManager time, PlayerController player, GameUI ui,
            Camera cam, SpriteRenderer ambientOverlay, int startingMoney, int marketSeed)
        {
            Grid = grid;
            Time = time;
            Player = player;
            UI = ui;
            _camera = cam;
            _ambientOverlay = ambientOverlay;
            MarketSeed = marketSeed;

            Crops = new CropDatabase();
            Art = new PlaceholderArt(Crops);
            Inventory = new InventorySystem(startingMoney);
            Market = new MarketSystem(Crops, marketSeed);
            Tools = new ToolManager(Crops);
            Save = new SaveSystem();

            Time.OnNewDay += HandleNewDay;
        }

        private void Update()
        {
            // Drive day/night overlay tint.
            if (_ambientOverlay != null && Time != null)
                _ambientOverlay.color = Time.GetAmbientOverlay();

            // Keep camera following the player smoothly.
            if (_camera != null && Player != null)
            {
                Vector3 target = Player.transform.position + new Vector3(0, 0, -10f);
                _camera.transform.position = Vector3.Lerp(
                    _camera.transform.position, target, UnityEngine.Time.deltaTime * 6f);
            }

            if (_statusTimer > 0f)
            {
                _statusTimer -= UnityEngine.Time.deltaTime;
            }

            // Global quick-save / quick-load.
            if (Input.GetKeyDown(KeyCode.F5)) { SaveGame(); }
            if (Input.GetKeyDown(KeyCode.F9)) { LoadGame(); }
        }

        public void SetStatus(string msg)
        {
            StatusMessage = msg;
            _statusTimer = 3f;
        }

        // ---- Tool use --------------------------------------------------

        /// <summary>
        /// Applies the currently selected tool to the tile the player faces.
        /// This is the heart of the farming loop.
        /// </summary>
        public void UseToolOnTargetTile()
        {
            if (IsPaused) return;
            var cell = Player.GetTargetCell();
            var tile = Grid.GetTile(cell.x, cell.y);
            if (tile == null) return;

            // Obstacle tiles can't be farmed.
            if (tile.GetComponent<Obstacle>() != null)
            {
                SetStatus("There's a rock in the way.");
                return;
            }

            switch (Tools.CurrentTool)
            {
                case ToolType.Hoe:
                    SetStatus(tile.Till() ? "Tilled the soil." : "Can't till here.");
                    break;

                case ToolType.WateringCan:
                    SetStatus(tile.Water() ? "Watered." : "Nothing to water here.");
                    break;

                case ToolType.Seeds:
                    TryPlant(tile);
                    break;

                case ToolType.Scythe:
                    TryHarvest(tile);
                    break;

                case ToolType.Hand:
                    SetStatus("Switch to a tool to work the land. (1-4)");
                    break;
            }
        }

        private void TryPlant(FarmTile tile)
        {
            string seedId = Tools.SelectedSeedId;
            if (seedId == null) { SetStatus("No seed selected."); return; }
            if (tile.state != TileState.Tilled) { SetStatus("Till the soil first."); return; }
            if (!Inventory.HasItem(ItemCategory.Seed, seedId))
            {
                var d = Crops.Get(seedId);
                SetStatus($"No {d.displayName} seeds. Buy some in the shop (Q).");
                return;
            }
            if (tile.Plant(seedId))
            {
                Inventory.RemoveItem(ItemCategory.Seed, seedId, 1);
                var d = Crops.Get(seedId);
                SetStatus($"Planted {d.displayName}.");
            }
        }

        private void TryHarvest(FarmTile tile)
        {
            string harvestedId = tile.Harvest(Crops);
            if (harvestedId == null)
            {
                SetStatus("Nothing ready to harvest here.");
                return;
            }
            var def = Crops.Get(harvestedId);
            Inventory.AddItem(ItemCategory.Crop, harvestedId, def.yieldAmount);
            SetStatus($"Harvested {def.yieldAmount}x {def.displayName}!");
        }

        // ---- Shop / economy --------------------------------------------

        public void ToggleShop()
        {
            ShopOpen = !ShopOpen;
        }

        public void CloseShop() => ShopOpen = false;

        /// <summary>Buy one packet (1 seed) of a crop at its fixed seed cost.</summary>
        public void BuySeed(string cropId, int amount = 1)
        {
            var def = Crops.Get(cropId);
            if (def == null) return;
            int cost = def.seedCost * amount;
            if (!Inventory.CanAfford(cost))
            {
                SetStatus("Not enough money.");
                return;
            }
            Inventory.SpendMoney(cost);
            Inventory.AddItem(ItemCategory.Seed, cropId, amount);
            SetStatus($"Bought {amount}x {def.displayName} seed (-${cost}).");
        }

        /// <summary>Sell harvested crops at the current fluctuating market price.</summary>
        public void SellCrop(string cropId, int amount = 1)
        {
            var def = Crops.Get(cropId);
            if (def == null) return;
            int have = Inventory.GetCount(ItemCategory.Crop, cropId);
            if (have <= 0) { SetStatus($"No {def.displayName} to sell."); return; }
            amount = Mathf.Min(amount, have);

            int unit = Market.GetSellPrice(cropId);
            int total = unit * amount;
            Inventory.RemoveItem(ItemCategory.Crop, cropId, amount);
            Inventory.AddMoney(total);
            SetStatus($"Sold {amount}x {def.displayName} (+${total}).");
        }

        public void SellAllOf(string cropId)
        {
            int have = Inventory.GetCount(ItemCategory.Crop, cropId);
            if (have > 0) SellCrop(cropId, have);
        }

        // ---- Day cycle -------------------------------------------------

        public void SleepEndDay()
        {
            if (IsPaused) return;
            Time.Sleep();
        }

        private void HandleNewDay(int newDay)
        {
            // 1) Grow every planted+watered crop one step; dry out soil.
            foreach (var tile in Grid.AllTiles)
                tile.OnNewDay(Crops);

            // 2) Update market prices for the new trading day.
            Market.AdvanceDay();

            SetStatus($"A new day dawns. Day {newDay}. Prices updated.");
        }

        // ---- Save / Load -----------------------------------------------

        public void SaveGame()
        {
            var data = Save.BuildSaveData(this);
            Save.Write(data);
            SetStatus("Game saved.");
        }

        public void LoadGame()
        {
            var data = Save.Read();
            if (data == null) { SetStatus("No save file found."); return; }
            Save.ApplySaveData(this, data);
            SetStatus("Game loaded.");
        }

        public bool HasSaveFile() => Save != null && Save.SaveExists();
    }
}
