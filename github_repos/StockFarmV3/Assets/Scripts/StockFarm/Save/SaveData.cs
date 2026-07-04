using System.Collections.Generic;

namespace StockFarm
{
    /// <summary>Serializable snapshot of one farm tile.</summary>
    [System.Serializable]
    public class TileSaveData
    {
        public int x;
        public int y;
        public int state;          // (int)TileState
        public bool watered;
        public string cropId;      // "" if empty
        public int growthDays;
        public bool wateredToday;
    }

    /// <summary>
    /// Root save object serialised to JSON via JsonUtility. Holds everything
    /// needed to restore a session: player, economy, time, inventory and farm.
    /// </summary>
    [System.Serializable]
    public class SaveData
    {
        public int version = 1;

        // Player
        public float playerX;
        public float playerY;
        public int facing;         // (int)FacingDirection

        // Economy / progression
        public int money;
        public int day;
        public int marketSeed;

        // Inventory (flattened stacks)
        public List<ItemStack> inventory = new();

        // Market
        public List<MarketEntry> market = new();

        // Farm tiles (only non-default ones are stored to keep saves small)
        public List<TileSaveData> tiles = new();
    }
}
