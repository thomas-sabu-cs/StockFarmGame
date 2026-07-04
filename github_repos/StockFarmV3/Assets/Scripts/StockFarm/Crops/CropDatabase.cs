using System.Collections.Generic;
using UnityEngine;

namespace StockFarm
{
    /// <summary>
    /// Central registry of every crop type in the game. Built in code so the
    /// game is playable immediately. Add new crops by adding entries to
    /// <see cref="BuildDefaultCrops"/> — every other system reads from here.
    /// </summary>
    public class CropDatabase
    {
        private readonly Dictionary<string, CropDefinition> _crops = new();
        private readonly List<string> _orderedIds = new();

        public CropDatabase()
        {
            BuildDefaultCrops();
        }

        private void Register(CropDefinition def)
        {
            _crops[def.id] = def;
            _orderedIds.Add(def.id);
        }

        /// <summary>
        /// Four starter crops, each tuned to a different "market personality":
        ///  - Wheat:  cheap, fast, very stable (blue-chip).
        ///  - Potato: medium cost/price, low volatility.
        ///  - Tomato: pricier, slower, medium volatility.
        ///  - Corn:   expensive, slowest, high volatility (penny-stock swings).
        /// </summary>
        private void BuildDefaultCrops()
        {
            Register(new CropDefinition(
                id: "wheat", displayName: "Wheat",
                growthStages: 3, daysPerStage: 1,
                seedCost: 5, basePrice: 12f, volatility: 0.04f, yieldAmount: 2,
                seedColor: new Color(0.85f, 0.78f, 0.30f),
                youngColor: new Color(0.55f, 0.75f, 0.30f),
                matureColor: new Color(0.93f, 0.82f, 0.25f)));

            Register(new CropDefinition(
                id: "potato", displayName: "Potato",
                growthStages: 3, daysPerStage: 2,
                seedCost: 15, basePrice: 45f, volatility: 0.08f, yieldAmount: 1,
                seedColor: new Color(0.62f, 0.45f, 0.30f),
                youngColor: new Color(0.40f, 0.65f, 0.35f),
                matureColor: new Color(0.78f, 0.58f, 0.36f)));

            Register(new CropDefinition(
                id: "tomato", displayName: "Tomato",
                growthStages: 4, daysPerStage: 2,
                seedCost: 30, basePrice: 90f, volatility: 0.15f, yieldAmount: 3,
                seedColor: new Color(0.80f, 0.35f, 0.30f),
                youngColor: new Color(0.35f, 0.70f, 0.35f),
                matureColor: new Color(0.90f, 0.20f, 0.18f)));

            Register(new CropDefinition(
                id: "corn", displayName: "Corn",
                growthStages: 4, daysPerStage: 3,
                seedCost: 60, basePrice: 200f, volatility: 0.28f, yieldAmount: 4,
                seedColor: new Color(0.95f, 0.90f, 0.45f),
                youngColor: new Color(0.45f, 0.72f, 0.32f),
                matureColor: new Color(0.98f, 0.83f, 0.20f)));
        }

        public CropDefinition Get(string id)
        {
            return _crops.TryGetValue(id, out var def) ? def : null;
        }

        public bool Has(string id) => _crops.ContainsKey(id);

        /// <summary>All crop ids in stable display order.</summary>
        public IReadOnlyList<string> AllIds => _orderedIds;

        public IEnumerable<CropDefinition> All
        {
            get
            {
                foreach (var id in _orderedIds)
                    yield return _crops[id];
            }
        }

        public int Count => _orderedIds.Count;
    }
}
