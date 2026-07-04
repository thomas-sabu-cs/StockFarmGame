using System;
using UnityEngine;

namespace StockFarm
{
    /// <summary>
    /// Tracks the currently selected tool and, when Seeds is selected, which
    /// crop's seed is active. Hotkeys 1..5 map to the ToolType order; pressing
    /// the Seeds key repeatedly cycles through owned/known seed types.
    ///
    /// This is plain C# (no MonoBehaviour) — input is forwarded from
    /// <see cref="PlayerController"/> so the logic stays testable.
    /// </summary>
    public class ToolManager
    {
        private readonly CropDatabase _crops;

        public ToolType CurrentTool { get; private set; } = ToolType.Hoe;

        // Index into CropDatabase.AllIds for the currently selected seed packet.
        public int SelectedSeedIndex { get; private set; } = 0;

        public event Action OnToolChanged;

        public ToolManager(CropDatabase crops)
        {
            _crops = crops;
        }

        public string SelectedSeedId
        {
            get
            {
                if (_crops.Count == 0) return null;
                int idx = Mathf.Clamp(SelectedSeedIndex, 0, _crops.Count - 1);
                return _crops.AllIds[idx];
            }
        }

        public void SelectTool(ToolType tool)
        {
            if (CurrentTool == tool && tool != ToolType.Seeds)
                return;

            // Re-selecting Seeds cycles to the next seed type.
            if (tool == ToolType.Seeds && CurrentTool == ToolType.Seeds)
            {
                CycleSeed();
                return;
            }

            CurrentTool = tool;
            OnToolChanged?.Invoke();
        }

        public void CycleSeed()
        {
            if (_crops.Count == 0) return;
            SelectedSeedIndex = (SelectedSeedIndex + 1) % _crops.Count;
            OnToolChanged?.Invoke();
        }

        public void SetSeedIndex(int index)
        {
            if (_crops.Count == 0) return;
            SelectedSeedIndex = Mathf.Clamp(index, 0, _crops.Count - 1);
            OnToolChanged?.Invoke();
        }

        /// <summary>Human-readable label for the HUD.</summary>
        public string CurrentLabel
        {
            get
            {
                if (CurrentTool == ToolType.Seeds)
                {
                    var def = _crops.Get(SelectedSeedId);
                    return def != null ? $"Seeds: {def.displayName}" : "Seeds";
                }
                return CurrentTool.ToString();
            }
        }
    }
}
