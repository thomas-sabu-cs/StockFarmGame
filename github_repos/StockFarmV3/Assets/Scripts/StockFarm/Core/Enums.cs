namespace StockFarm
{
    /// <summary>
    /// The visual / logical state of a single farm tile.
    /// Grass     -> default untouched ground (cannot plant).
    /// Tilled    -> hoed soil, ready for a seed.
    /// Planted   -> a seed/crop is growing in this tile.
    /// Watered   -> convenience flag handled separately on the tile, but kept
    ///              here for clarity when serialising simple states.
    /// </summary>
    public enum TileState
    {
        Grass = 0,
        Tilled = 1,
        Planted = 2
    }

    /// <summary>
    /// Tools the player can hold/select. The order also drives the
    /// number-key hotbar (1..5) in <see cref="ToolManager"/>.
    /// </summary>
    public enum ToolType
    {
        Hoe = 0,          // Till grass -> soil
        WateringCan = 1,  // Water planted crops
        Seeds = 2,        // Plant the currently selected seed
        Scythe = 3,       // Harvest fully grown crops
        Hand = 4          // Neutral / interact (open shop, etc.)
    }

    /// <summary>
    /// Four cardinal facing directions for the top-down character.
    /// </summary>
    public enum FacingDirection
    {
        Down = 0,
        Up = 1,
        Left = 2,
        Right = 3
    }

    /// <summary>
    /// Category for an inventory item. Seeds and Crops are both keyed by the
    /// crop id; the category disambiguates a "Wheat Seed" from a "Wheat" harvest.
    /// </summary>
    public enum ItemCategory
    {
        Seed = 0,
        Crop = 1
    }
}
