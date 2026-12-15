namespace Game.Gameplay
{
    /// <summary>
    /// Sorting layers from back to front, as defined in ProjectSettings/TagManager.asset.
    /// The order inside a layer is set per sprite.
    /// </summary>
    public static class SortingLayers
    {
        public const string Background = "Background";
        public const string FloorEffects = "FloorEffects";
        public const string Stations = "Stations";
        public const string Chefs = "Chefs";
        public const string WorldUI = "WorldUI";

        public static readonly string[] BackToFront = { Background, FloorEffects, Stations, Chefs, WorldUI };
    }
}
