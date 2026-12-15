namespace Game.AI
{
    /// <summary>
    /// Discrete action space of the AI chef. The integer values are the indices of the
    /// network's output neurons, so do not reorder them (saved models depend on it).
    /// </summary>
    public enum OpponentAction
    {
        ContinueCooking = 0,
        FlourThrow = 1,
        Freeze = 2,
        OilSpill = 3,
        StealIngredient = 4,
        Idle = 5,
        ReverseControls = 6,
        LightsOut = 7
    }

    public static class OpponentActions
    {
        public const int Count = 8;
    }
}
