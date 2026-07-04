using UnityEngine;

namespace StockFarm
{
    /// <summary>
    /// SINGLE ENTRY POINT. Add this component to ONE empty GameObject in a
    /// scene and press Play — it constructs the entire game (camera, grid,
    /// player, time, UI, economy) at runtime with procedurally generated
    /// placeholder art. No manual scene wiring required.
    ///
    /// This makes the project trivially playable while every system still lives
    /// in its own well-commented script for easy extension.
    /// </summary>
    [DefaultExecutionOrder(-100)]
    public class GameBootstrap : MonoBehaviour
    {
        [Header("Farm size (tiles)")]
        public int gridWidth = 16;
        public int gridHeight = 12;

        [Header("Economy")]
        public int startingMoney = 100;
        [Tooltip("Seed for the market RNG so price walks are reproducible.")]
        public int marketSeed = 0;

        [Header("Day cycle")]
        [Tooltip("Real seconds for one in-game day on the clock.")]
        public float secondsPerDay = 120f;

        [Header("Startup")]
        [Tooltip("If a save file exists, load it automatically on Play.")]
        public bool autoLoadSave = true;

        private GameWorld _world;

        private void Awake()
        {
            if (marketSeed == 0)
                marketSeed = System.Environment.TickCount & 0x7fffffff;

            BuildGame();
        }

        private void BuildGame()
        {
            // ---- Camera ------------------------------------------------
            Camera cam = Camera.main;
            if (cam == null)
            {
                var camGo = new GameObject("Main Camera");
                camGo.tag = "MainCamera";
                cam = camGo.AddComponent<Camera>();
            }
            cam.orthographic = true;
            cam.orthographicSize = 6f;
            cam.backgroundColor = new Color(0.20f, 0.28f, 0.18f);
            cam.transform.position = new Vector3(gridWidth / 2f, gridHeight / 2f, -10f);

            // ---- GameWorld hub ----------------------------------------
            var worldGo = new GameObject("GameWorld");
            _world = worldGo.AddComponent<GameWorld>();

            // ---- Farm grid --------------------------------------------
            var gridGo = new GameObject("FarmGrid");
            var grid = gridGo.AddComponent<FarmGrid>();

            // ---- Time manager -----------------------------------------
            var timeGo = new GameObject("TimeManager");
            var time = timeGo.AddComponent<TimeManager>();
            time.secondsPerDay = secondsPerDay;

            // ---- Player -----------------------------------------------
            var playerGo = new GameObject("Player");
            playerGo.transform.position = new Vector3(1f, 1f, 0f);
            playerGo.AddComponent<SpriteRenderer>();
            playerGo.AddComponent<Rigidbody2D>();
            var player = playerGo.AddComponent<PlayerController>();

            // ---- UI ----------------------------------------------------
            var uiGo = new GameObject("GameUI");
            var ui = uiGo.AddComponent<GameUI>();

            // ---- Day/night overlay (child of camera, covers the view) --
            var overlayGo = new GameObject("AmbientOverlay");
            overlayGo.transform.SetParent(cam.transform);
            overlayGo.transform.localPosition = new Vector3(0f, 0f, 1f);
            var overlaySr = overlayGo.AddComponent<SpriteRenderer>();
            // Built after art exists; assigned below.

            // ---- Wire systems together in dependency order ------------
            _world.Setup(grid, time, player, ui, cam, overlaySr, startingMoney, marketSeed);

            // Overlay needs a sprite from the art system (now created).
            overlaySr.sprite = _world.Art.WhitePixel;
            overlaySr.color = new Color(0, 0, 0, 0);
            overlaySr.sortingOrder = 100; // above all world sprites
            _world.Art.ApplyMaterial(overlaySr);
            // Scale the 1px sprite to blanket the whole camera view generously.
            float viewH = cam.orthographicSize * 2f;
            float viewW = viewH * ((float)Screen.width / Mathf.Max(1, Screen.height));
            overlayGo.transform.localScale = new Vector3(viewW * 2f, viewH * 2f, 1f);

            grid.Build(_world, gridWidth, gridHeight);
            player.Initialise(_world);
            time.Initialise(_world, 1);
            ui.Initialise(_world);

            GiveStartingInventory();

            // ---- Optional auto-load -----------------------------------
            if (autoLoadSave && _world.HasSaveFile())
            {
                _world.LoadGame();
            }

            Debug.Log("[StockFarm] Game built. Press Q for shop, Enter to sleep. Have fun!");
        }

        private void GiveStartingInventory()
        {
            // A handful of cheap wheat seeds so the player can start farming
            // immediately without visiting the shop first.
            _world.Inventory.AddItem(ItemCategory.Seed, "wheat", 5);
            _world.Inventory.AddItem(ItemCategory.Seed, "potato", 2);
            _world.Tools.SelectTool(ToolType.Hoe);
        }
    }
}
