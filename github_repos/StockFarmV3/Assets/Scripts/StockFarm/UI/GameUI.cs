using UnityEngine;

namespace StockFarm
{
    /// <summary>
    /// All in-game UI, drawn with Unity's immediate-mode GUI (OnGUI) so the
    /// game needs ZERO manual Canvas wiring to be playable. Renders:
    ///   - HUD: money, day/clock, current tool, status line, controls hint.
    ///   - Inventory panel (seeds + harvested crops with stack counts).
    ///   - Shop window (toggle with Q): buy seeds at fixed price, sell crops at
    ///     fluctuating market price, with day-over-day % change.
    ///   - Price chart: a per-crop line chart of recent market history.
    ///
    /// CUSTOM ART HOOK / PRODUCTION NOTE: for a shipping game you'd rebuild this
    /// with uGUI (Canvas + prefabs) or UI Toolkit. The logic it calls on
    /// GameWorld (BuySeed/SellCrop/etc.) stays the same.
    /// </summary>
    public class GameUI : MonoBehaviour
    {
        private GameWorld _world;

        // Cached GUI styles (built lazily on first OnGUI to stay main-thread safe).
        private GUIStyle _panel;
        private GUIStyle _header;
        private GUIStyle _label;
        private GUIStyle _small;
        private bool _stylesReady;
        private Texture2D _panelBg;
        private Texture2D _chartBg;

        // Scroll positions.
        private Vector2 _shopScroll;

        public void Initialise(GameWorld world)
        {
            _world = world;
        }

        private void EnsureStyles()
        {
            if (_stylesReady) return;

            _panelBg = MakeColorTex(new Color(0.10f, 0.12f, 0.14f, 0.92f));
            _chartBg = MakeColorTex(new Color(0.06f, 0.07f, 0.09f, 0.95f));

            _panel = new GUIStyle(GUI.skin.box);
            _panel.normal.background = _panelBg;
            _panel.padding = new RectOffset(10, 10, 10, 10);

            _header = new GUIStyle(GUI.skin.label)
            { fontSize = 16, fontStyle = FontStyle.Bold, normal = { textColor = Color.white } };

            _label = new GUIStyle(GUI.skin.label)
            { fontSize = 13, normal = { textColor = new Color(0.92f, 0.92f, 0.92f) } };

            _small = new GUIStyle(GUI.skin.label)
            { fontSize = 11, normal = { textColor = new Color(0.75f, 0.78f, 0.80f) } };

            _stylesReady = true;
        }

        private void OnGUI()
        {
            if (_world == null) return;
            EnsureStyles();

            DrawHud();
            DrawInventoryPanel();

            if (_world.ShopOpen)
                DrawShopWindow();
        }

        // ---- HUD -------------------------------------------------------
        private void DrawHud()
        {
            float w = 320f;
            GUILayout.BeginArea(new Rect(10, 10, w, 132), _panel);
            GUILayout.Label("STOCK FARM", _header);
            GUILayout.Label($"<b>${_world.Inventory.Money}</b>   {_world.Time.GetClockString()}",
                RichLabel());
            GUILayout.Label($"Tool:  {_world.Tools.CurrentLabel}", _label);
            GUILayout.Label(_world.StatusMessage, _small);
            GUILayout.EndArea();

            // Controls hint (bottom-left).
            GUILayout.BeginArea(new Rect(10, Screen.height - 86, 540, 76), _panel);
            GUILayout.Label(
                "WASD/Arrows: move   •   Space/E/Click: use tool   •   1 Hoe  2 Can  3 Seeds  4 Scythe  5 Hand",
                _small);
            GUILayout.Label(
                "Tab: cycle seed   •   Q: shop   •   Enter/Z: sleep (next day)   •   F5: save   F9: load",
                _small);
            GUILayout.EndArea();
        }

        private GUIStyle RichLabel()
        {
            var s = new GUIStyle(_label) { richText = true, fontSize = 15 };
            return s;
        }

        // ---- Inventory -------------------------------------------------
        private void DrawInventoryPanel()
        {
            float w = 230f;
            float x = Screen.width - w - 10f;
            GUILayout.BeginArea(new Rect(x, 10, w, 260), _panel);
            GUILayout.Label("Inventory", _header);

            bool any = false;
            foreach (var def in _world.Crops.All)
            {
                int seeds = _world.Inventory.GetCount(ItemCategory.Seed, def.id);
                int crops = _world.Inventory.GetCount(ItemCategory.Crop, def.id);
                if (seeds == 0 && crops == 0) continue;
                any = true;

                string line = def.displayName + ":";
                if (seeds > 0) line += $"  {seeds} seed";
                if (crops > 0) line += $"  {crops} crop";
                GUILayout.Label(line, _label);
            }
            if (!any) GUILayout.Label("(empty) — buy seeds in the shop", _small);

            GUILayout.EndArea();
        }

        // ---- Shop ------------------------------------------------------
        private void DrawShopWindow()
        {
            float w = 560f, h = 460f;
            float x = (Screen.width - w) / 2f;
            float y = (Screen.height - h) / 2f;

            GUILayout.BeginArea(new Rect(x, y, w, h), _panel);
            GUILayout.BeginHorizontal();
            GUILayout.Label("MARKET & SHOP", _header);
            GUILayout.FlexibleSpace();
            GUILayout.Label($"${_world.Inventory.Money}", RichLabel());
            if (GUILayout.Button("Close (Q)", GUILayout.Width(90)))
                _world.CloseShop();
            GUILayout.EndHorizontal();

            GUILayout.Label("Seeds bought at fixed price. Crops sell at the daily market price.", _small);
            GUILayout.Space(6);

            _shopScroll = GUILayout.BeginScrollView(_shopScroll);
            foreach (var def in _world.Crops.All)
            {
                DrawShopRow(def);
                GUILayout.Space(6);
            }
            GUILayout.EndScrollView();

            GUILayout.EndArea();
        }

        private void DrawShopRow(CropDefinition def)
        {
            int price = _world.Market.GetSellPrice(def.id);
            float change = _world.Market.GetDailyChangePercent(def.id);
            int owned = _world.Inventory.GetCount(ItemCategory.Crop, def.id);
            int seeds = _world.Inventory.GetCount(ItemCategory.Seed, def.id);

            GUILayout.BeginHorizontal(GUI.skin.box);

            // Left: name + stats.
            GUILayout.BeginVertical(GUILayout.Width(190));
            GUILayout.Label($"<b>{def.displayName}</b>", RichLabel());
            string chgColor = change >= 0 ? "#6fdd6f" : "#ff6b6b";
            string arrow = change >= 0 ? "\u25B2" : "\u25BC";
            GUILayout.Label(
                $"Price <b>${price}</b>  <color={chgColor}>{arrow} {change:0.0}%</color>",
                RichLabel());
            GUILayout.Label($"Seed ${def.seedCost} • vol {def.volatility:0.00}", _small);
            GUILayout.Label($"Own: {seeds} seed / {owned} crop", _small);
            GUILayout.EndVertical();

            // Middle: price chart.
            Rect chartRect = GUILayoutUtility.GetRect(160, 64);
            DrawPriceChart(chartRect, def);

            // Right: buy/sell buttons.
            GUILayout.BeginVertical(GUILayout.Width(150));
            if (GUILayout.Button($"Buy seed (${def.seedCost})"))
                _world.BuySeed(def.id, 1);
            if (GUILayout.Button($"Buy x5 (${def.seedCost * 5})"))
                _world.BuySeed(def.id, 5);
            GUI.enabled = owned > 0;
            if (GUILayout.Button($"Sell 1 (+${price})"))
                _world.SellCrop(def.id, 1);
            if (GUILayout.Button($"Sell all ({owned})"))
                _world.SellAllOf(def.id);
            GUI.enabled = true;
            GUILayout.EndVertical();

            GUILayout.EndHorizontal();
        }

        // ---- Price chart -----------------------------------------------
        /// <summary>
        /// Draws a simple line chart of a crop's recent price history inside the
        /// given rect, using the white-pixel sprite scaled into thin line dots.
        /// </summary>
        private void DrawPriceChart(Rect rect, CropDefinition def)
        {
            GUI.DrawTexture(rect, _chartBg);

            var entry = _world.Market.GetEntry(def.id);
            if (entry == null || entry.history.Count < 2) return;

            // Use up to the last 30 points.
            var hist = entry.history;
            int count = Mathf.Min(30, hist.Count);
            int start = hist.Count - count;

            float min = float.MaxValue, max = float.MinValue;
            for (int i = start; i < hist.Count; i++)
            {
                min = Mathf.Min(min, hist[i]);
                max = Mathf.Max(max, hist[i]);
            }
            if (Mathf.Approximately(min, max)) { max = min + 1f; }

            float pad = 4f;
            float innerW = rect.width - pad * 2f;
            float innerH = rect.height - pad * 2f;

            Color lineCol = _world.Market.GetDailyChangePercent(def.id) >= 0
                ? new Color(0.43f, 0.87f, 0.43f) : new Color(1f, 0.42f, 0.42f);

            Vector2 prev = Vector2.zero;
            for (int i = 0; i < count; i++)
            {
                float v = hist[start + i];
                float nx = count <= 1 ? 0f : (float)i / (count - 1);
                float ny = (v - min) / (max - min);
                float px = rect.x + pad + nx * innerW;
                float py = rect.y + pad + (1f - ny) * innerH;
                var p = new Vector2(px, py);
                if (i > 0) DrawLine(prev, p, lineCol, 1.5f);
                prev = p;
            }
        }

        /// <summary>Draw a line between two screen points using a rotated texture.</summary>
        private void DrawLine(Vector2 a, Vector2 b, Color color, float width)
        {
            Matrix4x4 saved = GUI.matrix;
            Color savedColor = GUI.color;

            Vector2 delta = b - a;
            float angle = Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg;
            float len = delta.magnitude;

            GUIUtility.RotateAroundPivot(angle, a);
            GUI.color = color;
            GUI.DrawTexture(new Rect(a.x, a.y - width / 2f, len, width), Texture2D.whiteTexture);

            GUI.matrix = saved;
            GUI.color = savedColor;
        }

        private static Texture2D MakeColorTex(Color c)
        {
            var t = new Texture2D(1, 1);
            t.SetPixel(0, 0, c);
            t.Apply();
            return t;
        }
    }
}
