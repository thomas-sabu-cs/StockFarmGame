using System.IO;
using UnityEngine;

namespace StockFarm
{
    /// <summary>
    /// JSON save/load to Application.persistentDataPath. Captures player
    /// position/facing, money, day, inventory, the full market state (prices +
    /// history) and every non-default farm tile.
    ///
    /// We use Unity's JsonUtility for portability. Only tiles that differ from
    /// the default (plain grass) are written, keeping save files compact.
    /// </summary>
    public class SaveSystem
    {
        private const string FileName = "stockfarm_save.json";

        private string FilePath => Path.Combine(Application.persistentDataPath, FileName);

        public bool SaveExists() => File.Exists(FilePath);

        // ---- Build snapshot from live game ----------------------------
        public SaveData BuildSaveData(GameWorld world)
        {
            var data = new SaveData
            {
                playerX = world.Player.transform.position.x,
                playerY = world.Player.transform.position.y,
                facing = (int)world.Player.Facing,
                money = world.Inventory.Money,
                day = world.Time.Day,
                marketSeed = world.MarketSeed,
                inventory = world.Inventory.ToSaveList(),
                market = world.Market.ToSaveList()
            };

            foreach (var tile in world.Grid.AllTiles)
            {
                // Skip default plain grass tiles to keep the file small.
                bool isDefault = tile.state == TileState.Grass && !tile.watered && tile.crop == null;
                if (isDefault) continue;
                data.tiles.Add(tile.ToSaveData());
            }
            return data;
        }

        // ---- Apply snapshot to live game ------------------------------
        public void ApplySaveData(GameWorld world, SaveData data)
        {
            world.Inventory.SetMoney(data.money);
            world.Inventory.LoadFromSaveList(data.inventory);
            world.Market.LoadFromSaveList(data.market, data.marketSeed);
            world.Time.SetDay(data.day);

            world.Player.WarpTo(data.playerX, data.playerY);
            world.Player.SetFacing((FacingDirection)data.facing);

            // Reset all tiles to default first, then apply saved ones.
            foreach (var tile in world.Grid.AllTiles)
            {
                tile.state = TileState.Grass;
                tile.watered = false;
                tile.crop = null;
                tile.RefreshVisuals();
            }
            if (data.tiles != null)
            {
                foreach (var t in data.tiles)
                {
                    var tile = world.Grid.GetTile(t.x, t.y);
                    if (tile != null) tile.LoadFromSaveData(t);
                }
            }
        }

        // ---- Disk I/O --------------------------------------------------
        public void Write(SaveData data)
        {
            try
            {
                string json = JsonUtility.ToJson(data, prettyPrint: true);
                File.WriteAllText(FilePath, json);
                Debug.Log($"[StockFarm] Saved to {FilePath}");
            }
            catch (System.Exception e)
            {
                Debug.LogError($"[StockFarm] Save failed: {e.Message}");
            }
        }

        public SaveData Read()
        {
            try
            {
                if (!File.Exists(FilePath)) return null;
                string json = File.ReadAllText(FilePath);
                return JsonUtility.FromJson<SaveData>(json);
            }
            catch (System.Exception e)
            {
                Debug.LogError($"[StockFarm] Load failed: {e.Message}");
                return null;
            }
        }

        public void DeleteSave()
        {
            if (File.Exists(FilePath)) File.Delete(FilePath);
        }
    }
}
