using UnityEngine;

namespace StockFarm
{
    /// <summary>
    /// Top-down 2D character controller.
    ///  - Movement: WASD / arrow keys (physics-based via Rigidbody2D).
    ///  - Facing: tracks last movement direction (4-way).
    ///  - Animation: idle + 4-direction walk using placeholder sprites that
    ///    flip between two walk frames while moving.
    ///  - Interaction: uses the currently selected tool on the tile directly
    ///    in front of the player (Space / E / left-click).
    ///  - Hotkeys 1..5 switch tools.
    ///  - Q opens/closes the shop;  Enter/Z sleeps to advance the day.
    ///
    /// CUSTOM ART HOOK: replace PlaceholderArt.GetPlayerSprite with an
    /// Animator + sprite sheets for proper character animation.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D))]
    public class PlayerController : MonoBehaviour
    {
        public float moveSpeed = 4.5f;
        public float walkFrameTime = 0.18f;

        private GameWorld _world;
        private Rigidbody2D _rb;
        private SpriteRenderer _sr;
        private GameObject _highlight;          // shows the targeted tile
        private SpriteRenderer _highlightSr;

        private FacingDirection _facing = FacingDirection.Down;
        private Vector2 _moveInput;
        private int _walkFrame;
        private float _walkTimer;

        public FacingDirection Facing => _facing;

        public void Initialise(GameWorld world)
        {
            _world = world;
            _rb = GetComponent<Rigidbody2D>();
            _rb.gravityScale = 0f;
            _rb.freezeRotation = true;
            _rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;

            _sr = GetComponent<SpriteRenderer>();
            if (_sr == null) _sr = gameObject.AddComponent<SpriteRenderer>();
            _sr.sortingOrder = SortingOrders.Player;
            _sr.sprite = _world.Art.GetPlayerSprite(_facing, 0);
            _world.Art.ApplyMaterial(_sr);

            // Collider so the player respects obstacles / boundaries.
            var col = gameObject.GetComponent<CapsuleCollider2D>();
            if (col == null) col = gameObject.AddComponent<CapsuleCollider2D>();
            col.size = new Vector2(0.6f, 0.8f);
            col.offset = new Vector2(0f, -0.05f);

            // Tile highlight indicator.
            _highlight = new GameObject("TileHighlight");
            _highlightSr = _highlight.AddComponent<SpriteRenderer>();
            _highlightSr.sprite = _world.Art.HighlightSprite;
            _highlightSr.sortingOrder = SortingOrders.Highlight;
            _world.Art.ApplyMaterial(_highlightSr);
        }

        private void Update()
        {
            if (_world == null || _world.IsPaused)
            {
                _moveInput = Vector2.zero;
                UpdateAnimation(false);
                return;
            }

            ReadMovementInput();
            ReadToolHotkeys();
            ReadActionInput();
            UpdateHighlight();
        }

        private void FixedUpdate()
        {
            if (_world == null || _world.IsPaused)
            {
                _rb.linearVelocity = Vector2.zero;
                return;
            }
            _rb.linearVelocity = _moveInput * moveSpeed;
        }

        // ---- Input -----------------------------------------------------

        private void ReadMovementInput()
        {
            float x = 0f, y = 0f;
            if (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow)) x -= 1f;
            if (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow)) x += 1f;
            if (Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow)) y += 1f;
            if (Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow)) y -= 1f;

            _moveInput = new Vector2(x, y);
            if (_moveInput.sqrMagnitude > 1f) _moveInput.Normalize();

            // Update facing from dominant axis.
            if (_moveInput.sqrMagnitude > 0.01f)
            {
                if (Mathf.Abs(x) > Mathf.Abs(y))
                    _facing = x > 0 ? FacingDirection.Right : FacingDirection.Left;
                else
                    _facing = y > 0 ? FacingDirection.Up : FacingDirection.Down;
            }

            UpdateAnimation(_moveInput.sqrMagnitude > 0.01f);
        }

        private void ReadToolHotkeys()
        {
            if (Input.GetKeyDown(KeyCode.Alpha1)) _world.Tools.SelectTool(ToolType.Hoe);
            if (Input.GetKeyDown(KeyCode.Alpha2)) _world.Tools.SelectTool(ToolType.WateringCan);
            if (Input.GetKeyDown(KeyCode.Alpha3)) _world.Tools.SelectTool(ToolType.Seeds);
            if (Input.GetKeyDown(KeyCode.Alpha4)) _world.Tools.SelectTool(ToolType.Scythe);
            if (Input.GetKeyDown(KeyCode.Alpha5)) _world.Tools.SelectTool(ToolType.Hand);
            // Tab cycles the active seed type when holding seeds.
            if (Input.GetKeyDown(KeyCode.Tab)) _world.Tools.CycleSeed();
        }

        private void ReadActionInput()
        {
            // Use tool on the tile in front.
            if (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.E)
                || Input.GetMouseButtonDown(0))
            {
                _world.UseToolOnTargetTile();
            }

            // Open / close shop.
            if (Input.GetKeyDown(KeyCode.Q))
                _world.ToggleShop();

            // Sleep / end the day.
            if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.Z))
                _world.SleepEndDay();
        }

        // ---- Targeting -------------------------------------------------

        /// <summary>The grid cell directly in front of the player.</summary>
        public Vector2Int GetTargetCell()
        {
            Vector2Int playerCell = _world.Grid.WorldToGrid(transform.position);
            Vector2Int dir = FacingToOffset(_facing);
            return playerCell + dir;
        }

        public static Vector2Int FacingToOffset(FacingDirection f)
        {
            switch (f)
            {
                case FacingDirection.Up: return new Vector2Int(0, 1);
                case FacingDirection.Down: return new Vector2Int(0, -1);
                case FacingDirection.Left: return new Vector2Int(-1, 0);
                case FacingDirection.Right: return new Vector2Int(1, 0);
            }
            return Vector2Int.zero;
        }

        private void UpdateHighlight()
        {
            var cell = GetTargetCell();
            bool valid = _world.Grid.InBounds(cell.x, cell.y);
            _highlightSr.enabled = valid;
            if (valid)
                _highlight.transform.position = _world.Grid.GridToWorld(cell.x, cell.y);
        }

        // ---- Animation -------------------------------------------------

        private void UpdateAnimation(bool moving)
        {
            if (_sr == null) return;
            if (moving)
            {
                _walkTimer += Time.deltaTime;
                if (_walkTimer >= walkFrameTime)
                {
                    _walkTimer = 0f;
                    _walkFrame = 1 - _walkFrame;
                }
            }
            else
            {
                _walkFrame = 0; // idle frame
            }
            _sr.sprite = _world.Art.GetPlayerSprite(_facing, _walkFrame);
        }

        // ---- Save / Load ----------------------------------------------
        public void SetFacing(FacingDirection f)
        {
            _facing = f;
            if (_sr != null) _sr.sprite = _world.Art.GetPlayerSprite(_facing, 0);
        }

        public void WarpTo(float x, float y)
        {
            transform.position = new Vector3(x, y, 0f);
        }
    }
}
