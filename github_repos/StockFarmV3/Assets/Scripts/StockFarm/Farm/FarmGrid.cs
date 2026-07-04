using System.Collections.Generic;
using UnityEngine;

namespace StockFarm
{
    /// <summary>
    /// Builds and owns the grid of <see cref="FarmTile"/> cells. Each cell is a
    /// GameObject with a ground SpriteRenderer and a child crop SpriteRenderer.
    /// Also spawns simple collidable obstacles (rocks) and an invisible boundary
    /// fence so the player can't walk off the farm.
    ///
    /// Grid <-> world mapping: tile (x, y) sits at world position (x, y). Tiles
    /// are 1x1 world units. Cell centres are integer coordinates.
    /// </summary>
    public class FarmGrid : MonoBehaviour
    {
        public int width = 16;
        public int height = 12;

        private FarmTile[,] _tiles;
        private GameWorld _world;

        public int Width => width;
        public int Height => height;

        public void Build(GameWorld world, int w, int h)
        {
            _world = world;
            width = w;
            height = h;
            _tiles = new FarmTile[width, height];

            var art = world.Art;

            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    var cellGo = new GameObject($"Tile_{x}_{y}");
                    cellGo.transform.SetParent(transform);
                    cellGo.transform.position = new Vector3(x, y, 0f);

                    var ground = cellGo.AddComponent<SpriteRenderer>();
                    ground.sprite = art.GrassTile;
                    ground.sortingOrder = SortingOrders.Ground;
                    art.ApplyMaterial(ground);

                    // Crop overlay child renders above the ground.
                    var cropGo = new GameObject("Crop");
                    cropGo.transform.SetParent(cellGo.transform);
                    cropGo.transform.localPosition = new Vector3(0f, 0.15f, 0f);
                    var cropRenderer = cropGo.AddComponent<SpriteRenderer>();
                    cropRenderer.sortingOrder = SortingOrders.Crop;
                    cropRenderer.enabled = false;
                    art.ApplyMaterial(cropRenderer);

                    var tile = cellGo.AddComponent<FarmTile>();
                    tile.Initialise(world, x, y, ground, cropRenderer);
                    _tiles[x, y] = tile;
                }
            }

            BuildBoundary();
            SpawnObstacles(world);
        }

        public bool InBounds(int x, int y) => x >= 0 && x < width && y >= 0 && y < height;

        public FarmTile GetTile(int x, int y) => InBounds(x, y) ? _tiles[x, y] : null;

        /// <summary>World position -> nearest grid coordinate.</summary>
        public Vector2Int WorldToGrid(Vector3 worldPos)
            => new Vector2Int(Mathf.RoundToInt(worldPos.x), Mathf.RoundToInt(worldPos.y));

        public Vector3 GridToWorld(int x, int y) => new Vector3(x, y, 0f);

        /// <summary>Iterate every tile (used by save + new-day systems).</summary>
        public IEnumerable<FarmTile> AllTiles
        {
            get
            {
                for (int y = 0; y < height; y++)
                    for (int x = 0; x < width; x++)
                        yield return _tiles[x, y];
            }
        }

        // ---- Collision -------------------------------------------------

        /// <summary>
        /// Invisible edge colliders forming a fence around the playable area so
        /// the Rigidbody2D player is physically contained.
        /// </summary>
        private void BuildBoundary()
        {
            var boundary = new GameObject("Boundary");
            boundary.transform.SetParent(transform);

            float halfW = width / 2f;
            float halfH = height / 2f;
            float cx = (width - 1) / 2f;
            float cy = (height - 1) / 2f;
            float t = 0.5f; // thickness

            // left, right, bottom, top
            AddEdge(boundary, new Vector2(-0.5f - t / 2f + 0f, cy), new Vector2(t, height + 1));
            AddEdge(boundary, new Vector2(width - 0.5f + t / 2f, cy), new Vector2(t, height + 1));
            AddEdge(boundary, new Vector2(cx, -0.5f - t / 2f), new Vector2(width + 1, t));
            AddEdge(boundary, new Vector2(cx, height - 0.5f + t / 2f), new Vector2(width + 1, t));
        }

        private void AddEdge(GameObject parent, Vector2 pos, Vector2 size)
        {
            var go = new GameObject("Edge");
            go.transform.SetParent(parent.transform);
            go.transform.position = pos;
            var col = go.AddComponent<BoxCollider2D>();
            col.size = size;
        }

        /// <summary>
        /// A few decorative rocks with colliders so the world isn't empty and to
        /// demonstrate the collision system. They occupy grass tiles and block
        /// both movement and tilling.
        /// </summary>
        private void SpawnObstacles(GameWorld world)
        {
            var rng = new System.Random(12345);
            int rockCount = Mathf.Clamp((width * height) / 30, 3, 10);
            int placed = 0;
            int attempts = 0;
            while (placed < rockCount && attempts < 200)
            {
                attempts++;
                int x = rng.Next(0, width);
                int y = rng.Next(0, height);
                var tile = _tiles[x, y];
                // Keep the spawn/start area (bottom-left) clear.
                if (x <= 2 && y <= 2) continue;
                if (tile.GetComponent<Obstacle>() != null) continue;

                var rock = new GameObject("Rock");
                rock.transform.SetParent(tile.transform);
                rock.transform.localPosition = new Vector3(0f, 0.1f, 0f);
                var sr = rock.AddComponent<SpriteRenderer>();
                sr.sprite = world.Art.RockSprite;
                sr.sortingOrder = SortingOrders.Obstacle;
                world.Art.ApplyMaterial(sr);
                var col = rock.AddComponent<BoxCollider2D>();
                col.size = new Vector2(0.8f, 0.8f);

                tile.gameObject.AddComponent<Obstacle>();
                placed++;
            }
        }
    }

    /// <summary>Marker component: a tile with an obstacle cannot be tilled/walked.</summary>
    public class Obstacle : MonoBehaviour { }

    /// <summary>Centralised sprite sorting orders so layering is consistent.</summary>
    public static class SortingOrders
    {
        public const int Ground = 0;
        public const int Obstacle = 5;
        public const int Crop = 6;
        public const int Highlight = 8;
        public const int Player = 10;
    }
}
