using UnityEngine;

namespace StockFarm
{
    /// <summary>
    /// Static design data describing a crop type. These are created in code by
    /// <see cref="CropDatabase"/> so the whole game can boot with zero manual
    /// asset wiring. If you later want designer-friendly editing, convert this
    /// into a ScriptableObject (add [CreateAssetMenu]) — the fields map 1:1.
    /// </summary>
    [System.Serializable]
    public class CropDefinition
    {
        // Unique identifier, e.g. "wheat". Used as the inventory + market key.
        public string id;
        public string displayName;

        // Number of in-game days the crop spends growing before it becomes
        // harvestable. The crop advances one stage per watered day.
        public int growthStages;     // e.g. 3 => seedling -> mid -> grown
        public int daysPerStage;     // days the crop must be watered per stage

        // Economy. Seeds are bought at a fixed price; harvests sell at the
        // fluctuating market price seeded from basePrice.
        public int seedCost;
        public float basePrice;      // starting market price of the harvest

        // Daily volatility of the harvest price (0..1). Higher = "penny stock"
        // wild swings; lower = blue-chip stability. Drives MarketSystem.
        public float volatility;

        // How many crop items you get when harvesting one mature plant.
        public int yieldAmount;

        // Placeholder art colours. ----------------------------------------
        // CUSTOM ART HOOK: replace the procedurally generated swatches in
        // PlaceholderArt with real sprites keyed by `id` + stage index.
        public Color seedColor;      // tint of the seed item icon
        public Color youngColor;     // early growth stage colour
        public Color matureColor;    // harvestable stage colour

        public CropDefinition(string id, string displayName, int growthStages, int daysPerStage,
            int seedCost, float basePrice, float volatility, int yieldAmount,
            Color seedColor, Color youngColor, Color matureColor)
        {
            this.id = id;
            this.displayName = displayName;
            this.growthStages = growthStages;
            this.daysPerStage = daysPerStage;
            this.seedCost = seedCost;
            this.basePrice = basePrice;
            this.volatility = volatility;
            this.yieldAmount = yieldAmount;
            this.seedColor = seedColor;
            this.youngColor = youngColor;
            this.matureColor = matureColor;
        }

        /// <summary>Total watered-days required from planting to harvestable.</summary>
        public int TotalGrowthDays => growthStages * daysPerStage;
    }
}
