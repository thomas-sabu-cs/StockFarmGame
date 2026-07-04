using System.Collections.Generic;
using UnityEngine;

namespace StockFarm
{
    /// <summary>
    /// Generates ALL game sprites procedurally at runtime as simple coloured
    /// shapes. This keeps the project playable with zero imported art.
    ///
    /// ====================== CUSTOM ART HOOK ============================
    /// To use real pixel art instead:
    ///   1. Import your sprites into Assets/Sprites and set them up as Sprites.
    ///   2. Replace the corresponding getters below to load/return your Sprite
    ///      (e.g. via a serialized field or Resources.Load).
    ///   3. Keep the public property/method signatures identical so the rest of
    ///      the game keeps working unchanged.
    /// Suggested mapping:
    ///   GrassTile / TilledSoilTile / WateredSoilTile -> 16x16 tile art
    ///   RockSprite                                    -> obstacle art
    ///   GetCropSprite(id, stage, ...)                 -> per-crop stage frames
    ///   GetPlayerSprite(dir, walkFrame)               -> 4-dir character frames
    /// ===================================================================
    /// </summary>
    public class PlaceholderArt
    {
        private const int Pixels = 32;               // texture resolution per tile
        private const float PPU = 32f;               // pixels-per-unit => 1 tile = 1 world unit

        private readonly CropDatabase _crops;
        private readonly Dictionary<string, Sprite> _cache = new();

        public Sprite GrassTile { get; private set; }
        public Sprite TilledSoilTile { get; private set; }
        public Sprite WateredSoilTile { get; private set; }
        public Sprite RockSprite { get; private set; }
        public Sprite HighlightSprite { get; private set; }
        public Sprite WhitePixel { get; private set; }   // for UI bars/charts

        /// <summary>
        /// Shared UNLIT sprite material. The project uses the URP 2D renderer,
        /// which can render sprites dark when there is no 2D light in the scene.
        /// Assigning the always-included "Sprites/Default" (unlit) shader makes
        /// every sprite render at full colour regardless of scene lighting,
        /// while still respecting SpriteRenderer.color (used for day/night tint).
        /// </summary>
        public Material SpriteMaterial { get; private set; }

        public PlaceholderArt(CropDatabase crops)
        {
            _crops = crops;
            BuildBaseSprites();
            BuildSharedMaterial();
        }

        private void BuildSharedMaterial()
        {
            var shader = Shader.Find("Sprites/Default");
            if (shader != null)
                SpriteMaterial = new Material(shader);
        }

        /// <summary>Apply the shared unlit material to a renderer (null-safe).</summary>
        public void ApplyMaterial(SpriteRenderer sr)
        {
            if (sr != null && SpriteMaterial != null)
                sr.sharedMaterial = SpriteMaterial;
        }

        private void BuildBaseSprites()
        {
            GrassTile = MakeTile(new Color(0.36f, 0.62f, 0.30f), new Color(0.32f, 0.56f, 0.27f));
            TilledSoilTile = MakeFurrowedTile(new Color(0.46f, 0.33f, 0.22f), new Color(0.38f, 0.27f, 0.17f));
            WateredSoilTile = MakeFurrowedTile(new Color(0.34f, 0.24f, 0.16f), new Color(0.27f, 0.19f, 0.12f));
            RockSprite = MakeRock();
            HighlightSprite = MakeHighlight();
            WhitePixel = MakeSolid(Color.white, 4);
        }

        // ---- Public sprite getters -------------------------------------

        /// <summary>Crop overlay sprite for a given growth stage.</summary>
        public Sprite GetCropSprite(string cropId, int stage, int totalStages, bool mature)
        {
            string key = $"crop_{cropId}_{stage}_{(mature ? 1 : 0)}";
            if (_cache.TryGetValue(key, out var cached)) return cached;

            var def = _crops.Get(cropId);
            // Interpolate colour from young -> mature based on stage progress.
            float t = totalStages <= 1 ? 1f : (float)stage / (totalStages - 1);
            Color color = Color.Lerp(def.youngColor, def.matureColor, t);
            float heightFactor = Mathf.Lerp(0.30f, 0.95f, t);

            var sprite = MakePlant(color, heightFactor, mature, def.matureColor);
            _cache[key] = sprite;
            return sprite;
        }

        /// <summary>Small square icon for inventory/shop (seed or crop).</summary>
        public Sprite GetItemIcon(string cropId, ItemCategory category)
        {
            string key = $"icon_{category}_{cropId}";
            if (_cache.TryGetValue(key, out var cached)) return cached;

            var def = _crops.Get(cropId);
            Color color = category == ItemCategory.Seed ? def.seedColor : def.matureColor;
            var sprite = category == ItemCategory.Seed
                ? MakeSeedIcon(color)
                : MakeSolidRounded(color);
            _cache[key] = sprite;
            return sprite;
        }

        /// <summary>
        /// Character sprite for a facing direction and walk frame (0 or 1).
        /// A simple capsule-body figure tinted by direction with a small
        /// "face" marker showing where the player is looking.
        /// </summary>
        public Sprite GetPlayerSprite(FacingDirection dir, int walkFrame)
        {
            string key = $"player_{dir}_{walkFrame}";
            if (_cache.TryGetValue(key, out var cached)) return cached;
            var sprite = MakePlayer(dir, walkFrame);
            _cache[key] = sprite;
            return sprite;
        }

        // ---- Texture builders ------------------------------------------

        private Sprite MakeTile(Color a, Color b)
        {
            var tex = NewTex();
            var rng = new System.Random(1);
            for (int y = 0; y < Pixels; y++)
                for (int x = 0; x < Pixels; x++)
                {
                    Color c = (rng.NextDouble() < 0.25) ? b : a;
                    tex.SetPixel(x, y, c);
                }
            return Finish(tex);
        }

        private Sprite MakeFurrowedTile(Color soil, Color furrow)
        {
            var tex = NewTex();
            for (int y = 0; y < Pixels; y++)
                for (int x = 0; x < Pixels; x++)
                {
                    // Horizontal furrow lines every 8px.
                    Color c = (y % 8 == 0) ? furrow : soil;
                    tex.SetPixel(x, y, c);
                }
            return Finish(tex);
        }

        private Sprite MakeRock()
        {
            var tex = NewTex(true);
            Color rock = new Color(0.55f, 0.55f, 0.58f);
            Color shadow = new Color(0.40f, 0.40f, 0.43f);
            Vector2 c = new Vector2(Pixels / 2f, Pixels / 2f);
            for (int y = 0; y < Pixels; y++)
                for (int x = 0; x < Pixels; x++)
                {
                    float d = Vector2.Distance(new Vector2(x, y), c);
                    if (d < Pixels * 0.42f)
                        tex.SetPixel(x, y, y < Pixels / 2 ? shadow : rock);
                }
            return Finish(tex);
        }

        private Sprite MakePlant(Color color, float heightFactor, bool mature, Color fruitColor)
        {
            var tex = NewTex(true);
            int stalkH = Mathf.RoundToInt(Pixels * heightFactor);
            int cx = Pixels / 2;
            Color stem = new Color(color.r * 0.6f, color.g * 0.8f, color.b * 0.5f);

            // Stem
            for (int y = 2; y < stalkH; y++)
                for (int x = cx - 1; x <= cx + 1; x++)
                    tex.SetPixel(x, y, stem);

            // Leaves / canopy as a blob near the top.
            int blobR = Mathf.RoundToInt(Pixels * 0.18f * (0.6f + heightFactor));
            Vector2 top = new Vector2(cx, stalkH);
            for (int y = 0; y < Pixels; y++)
                for (int x = 0; x < Pixels; x++)
                {
                    if (Vector2.Distance(new Vector2(x, y), top) < blobR)
                        tex.SetPixel(x, y, color);
                }

            // Mature crops get a bright fruit dot to read as "ready".
            if (mature)
            {
                for (int y = 0; y < Pixels; y++)
                    for (int x = 0; x < Pixels; x++)
                    {
                        if (Vector2.Distance(new Vector2(x, y), top) < blobR * 0.45f)
                            tex.SetPixel(x, y, fruitColor);
                    }
            }
            return Finish(tex);
        }

        private Sprite MakePlayer(FacingDirection dir, int walkFrame)
        {
            var tex = NewTex(true);
            Color body = new Color(0.20f, 0.45f, 0.80f);   // blue shirt
            Color skin = new Color(0.95f, 0.78f, 0.62f);
            Color face = new Color(0.10f, 0.10f, 0.12f);

            int cx = Pixels / 2;
            // Body (rounded rectangle) in lower 60%.
            for (int y = 3; y < Pixels * 0.62f; y++)
                for (int x = cx - 6; x <= cx + 6; x++)
                    tex.SetPixel(x, y, body);

            // Head (skin circle) upper area.
            Vector2 head = new Vector2(cx, Pixels * 0.72f);
            for (int y = 0; y < Pixels; y++)
                for (int x = 0; x < Pixels; x++)
                    if (Vector2.Distance(new Vector2(x, y), head) < 6f)
                        tex.SetPixel(x, y, skin);

            // Facing marker: a couple of dark pixels on the head showing gaze.
            Vector2 look = head;
            switch (dir)
            {
                case FacingDirection.Down: look += new Vector2(0, -3); break;
                case FacingDirection.Up: look += new Vector2(0, 3); break;
                case FacingDirection.Left: look += new Vector2(-3, 0); break;
                case FacingDirection.Right: look += new Vector2(3, 0); break;
            }
            for (int y = -1; y <= 1; y++)
                for (int x = -1; x <= 1; x++)
                    SafeSet(tex, (int)look.x + x, (int)look.y + y, face);

            // Walk frame: shift a small "leg" pixel to fake a step.
            int legShift = walkFrame == 0 ? -2 : 2;
            for (int x = cx - 4 + legShift; x <= cx - 2 + legShift; x++)
                SafeSet(tex, x, 2, new Color(0.15f, 0.15f, 0.2f));
            for (int x = cx + 2 - legShift; x <= cx + 4 - legShift; x++)
                SafeSet(tex, x, 2, new Color(0.15f, 0.15f, 0.2f));

            return Finish(tex);
        }

        private Sprite MakeHighlight()
        {
            var tex = NewTex(true);
            Color c = new Color(1f, 1f, 1f, 0.55f);
            for (int i = 0; i < Pixels; i++)
            {
                tex.SetPixel(i, 0, c); tex.SetPixel(i, Pixels - 1, c);
                tex.SetPixel(0, i, c); tex.SetPixel(Pixels - 1, i, c);
                tex.SetPixel(i, 1, c); tex.SetPixel(i, Pixels - 2, c);
                tex.SetPixel(1, i, c); tex.SetPixel(Pixels - 2, i, c);
            }
            return Finish(tex);
        }

        private Sprite MakeSeedIcon(Color color)
        {
            var tex = NewTex(true);
            Color bag = new Color(0.80f, 0.72f, 0.55f);
            // little sack
            for (int y = 2; y < Pixels - 6; y++)
                for (int x = 6; x < Pixels - 6; x++)
                    tex.SetPixel(x, y, bag);
            // seeds peeking out (crop colour)
            Vector2 top = new Vector2(Pixels / 2f, Pixels - 8);
            for (int y = 0; y < Pixels; y++)
                for (int x = 0; x < Pixels; x++)
                    if (Vector2.Distance(new Vector2(x, y), top) < 5f)
                        tex.SetPixel(x, y, color);
            return Finish(tex);
        }

        private Sprite MakeSolidRounded(Color color)
        {
            var tex = NewTex(true);
            Vector2 c = new Vector2(Pixels / 2f, Pixels / 2f);
            for (int y = 0; y < Pixels; y++)
                for (int x = 0; x < Pixels; x++)
                    if (Vector2.Distance(new Vector2(x, y), c) < Pixels * 0.42f)
                        tex.SetPixel(x, y, color);
            return Finish(tex);
        }

        private Sprite MakeSolid(Color color, int size)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            { filterMode = FilterMode.Point };
            var pixels = new Color[size * size];
            for (int i = 0; i < pixels.Length; i++) pixels[i] = color;
            tex.SetPixels(pixels);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
        }

        // ---- Low-level helpers -----------------------------------------

        private Texture2D NewTex(bool transparent = false)
        {
            var tex = new Texture2D(Pixels, Pixels, TextureFormat.RGBA32, false)
            { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            if (transparent)
            {
                var clear = new Color[Pixels * Pixels];
                for (int i = 0; i < clear.Length; i++) clear[i] = Color.clear;
                tex.SetPixels(clear);
            }
            return tex;
        }

        private void SafeSet(Texture2D tex, int x, int y, Color c)
        {
            if (x >= 0 && x < Pixels && y >= 0 && y < Pixels) tex.SetPixel(x, y, c);
        }

        private Sprite Finish(Texture2D tex)
        {
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, Pixels, Pixels), new Vector2(0.5f, 0.5f), PPU);
        }
    }
}
