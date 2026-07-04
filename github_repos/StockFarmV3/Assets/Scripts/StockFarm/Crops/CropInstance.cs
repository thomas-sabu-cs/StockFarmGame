namespace StockFarm
{
    /// <summary>
    /// Runtime state of a single growing crop sitting on a tile.
    /// Growth is day-driven: each day the crop is watered, growthDays
    /// increases by one. When growthDays >= TotalGrowthDays it is harvestable.
    /// </summary>
    public class CropInstance
    {
        public string cropId;
        public int growthDays;       // total watered-days accumulated
        public bool wateredToday;

        public CropInstance(string cropId)
        {
            this.cropId = cropId;
            growthDays = 0;
            wateredToday = false;
        }

        /// <summary>Current visual stage index (0..growthStages-1).</summary>
        public int GetStageIndex(CropDefinition def)
        {
            int stage = growthDays / def.daysPerStage;
            if (stage >= def.growthStages) stage = def.growthStages - 1;
            return stage;
        }

        public bool IsHarvestable(CropDefinition def) => growthDays >= def.TotalGrowthDays;

        /// <summary>
        /// Apply one day of growth. Only advances if watered. Returns true if
        /// the crop actually grew this day.
        /// </summary>
        public bool AdvanceDay(CropDefinition def)
        {
            bool grew = false;
            if (wateredToday && growthDays < def.TotalGrowthDays)
            {
                growthDays++;
                grew = true;
            }
            wateredToday = false; // must be re-watered each new day
            return grew;
        }
    }
}
