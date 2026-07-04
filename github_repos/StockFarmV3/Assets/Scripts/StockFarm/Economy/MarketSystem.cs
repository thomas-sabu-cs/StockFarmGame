using System;
using System.Collections.Generic;
using UnityEngine;

namespace StockFarm
{
    /// <summary>
    /// Per-crop market state: current price plus a rolling price history used to
    /// draw the trend chart.
    /// </summary>
    [System.Serializable]
    public class MarketEntry
    {
        public string cropId;
        public float currentPrice;
        public List<float> history = new();   // one entry per day (index 0 = day 1)
    }

    /// <summary>
    /// A simple "stock market" for crops. Each crop's sell price performs a
    /// random walk every new day, scaled by that crop's volatility. Prices are
    /// mean-reverting toward the crop's base price so they never run away to
    /// zero or infinity — but volatile crops swing far more wildly than stable
    /// ones, giving a penny-stock vs blue-chip feel.
    ///
    /// Seeds are NOT part of the market — they are always bought at the fixed
    /// CropDefinition.seedCost. Only harvested crops sell at market price.
    /// </summary>
    public class MarketSystem
    {
        private readonly CropDatabase _crops;
        private readonly Dictionary<string, MarketEntry> _entries = new();
        private System.Random _rng;

        // How strongly prices are pulled back toward their base price each day.
        private const float MeanReversion = 0.15f;
        // Hard clamp so prices stay within a sane band of the base price.
        private const float MinPriceFactor = 0.25f;
        private const float MaxPriceFactor = 3.0f;
        private const int MaxHistory = 60; // keep ~2 months of daily prices

        /// <summary>Raised after prices are advanced for a new day.</summary>
        public event Action OnPricesUpdated;

        public MarketSystem(CropDatabase crops, int seed)
        {
            _crops = crops;
            _rng = new System.Random(seed);
            InitialiseFresh();
        }

        private void InitialiseFresh()
        {
            _entries.Clear();
            foreach (var def in _crops.All)
            {
                var entry = new MarketEntry
                {
                    cropId = def.id,
                    currentPrice = def.basePrice
                };
                entry.history.Add(def.basePrice);
                _entries[def.id] = entry;
            }
        }

        public float GetPrice(string cropId)
            => _entries.TryGetValue(cropId, out var e) ? e.currentPrice : 0f;

        public int GetSellPrice(string cropId)
            => Mathf.Max(1, Mathf.RoundToInt(GetPrice(cropId)));

        public MarketEntry GetEntry(string cropId)
            => _entries.TryGetValue(cropId, out var e) ? e : null;

        public IEnumerable<MarketEntry> AllEntries => _entries.Values;

        /// <summary>
        /// Day-over-day percentage change for a crop, for the UI ("+4.2%").
        /// </summary>
        public float GetDailyChangePercent(string cropId)
        {
            if (!_entries.TryGetValue(cropId, out var e) || e.history.Count < 2)
                return 0f;
            float prev = e.history[e.history.Count - 2];
            if (prev <= 0f) return 0f;
            return (e.currentPrice - prev) / prev * 100f;
        }

        /// <summary>
        /// Advance every crop's price by one trading day. Call this once when a
        /// new day begins (from <see cref="TimeManager"/>).
        /// </summary>
        public void AdvanceDay()
        {
            foreach (var def in _crops.All)
            {
                var entry = _entries[def.id];

                // Random shock in roughly [-volatility, +volatility].
                double shock = (_rng.NextDouble() * 2.0 - 1.0) * def.volatility;

                // Mean reversion toward base price (as a fraction of base).
                float reversion = (def.basePrice - entry.currentPrice) / def.basePrice * MeanReversion;

                float multiplier = 1f + (float)shock + reversion;
                float newPrice = entry.currentPrice * multiplier;

                // Clamp to a band around the base price.
                float min = def.basePrice * MinPriceFactor;
                float max = def.basePrice * MaxPriceFactor;
                entry.currentPrice = Mathf.Clamp(newPrice, min, max);

                entry.history.Add(entry.currentPrice);
                if (entry.history.Count > MaxHistory)
                    entry.history.RemoveAt(0);
            }

            OnPricesUpdated?.Invoke();
        }

        // ---- Save / Load ----------------------------------------------
        public List<MarketEntry> ToSaveList()
        {
            var list = new List<MarketEntry>();
            foreach (var e in _entries.Values)
            {
                list.Add(new MarketEntry
                {
                    cropId = e.cropId,
                    currentPrice = e.currentPrice,
                    history = new List<float>(e.history)
                });
            }
            return list;
        }

        public void LoadFromSaveList(List<MarketEntry> list, int rngSeed)
        {
            _rng = new System.Random(rngSeed);
            if (list == null || list.Count == 0)
            {
                InitialiseFresh();
            }
            else
            {
                foreach (var saved in list)
                {
                    if (_entries.TryGetValue(saved.cropId, out var e))
                    {
                        e.currentPrice = saved.currentPrice;
                        e.history = saved.history ?? new List<float> { e.currentPrice };
                    }
                }
            }
            OnPricesUpdated?.Invoke();
        }
    }
}
