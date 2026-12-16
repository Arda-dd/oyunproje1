namespace Game.Audio
{
    /// <summary>
    /// Every sound effect. Clips live in Resources/Audio/Sfx and are named after the id in snake_case,
    /// with a number for variations (Pickup → pickup_1.ogg, pickup_2.ogg).
    /// </summary>
    public enum SoundId
    {
        Pickup,
        Chop,
        Pot,
        Plate,
        Trash,
        Deliver,
        Cooked,
        Burn,
        Throw,
        Freeze,
        Oil,
        Steal,
        Slip,
        LightsOut,
        ReverseControls,
        RoundEnd
    }
}
