using Game.Gameplay;
using UnityEditor;
using UnityEngine;

namespace Game.Editor.DebugTools
{
    /// <summary>Shows the darkness picture in Play mode without waiting for the AI to pick LightsOut (for testing and the video).</summary>
    internal static class DarknessDebugMenu
    {
        private const string PlayerItem = "Tools/Debug/Lights Out on Player (4s)";
        private const string OpponentItem = "Tools/Debug/Lights Out on Opponent (4s)";

        [MenuItem(PlayerItem)]
        private static void DarkenPlayer() => DarknessOverlay.Darken(ChefSide.Player, 4f);

        [MenuItem(OpponentItem)]
        private static void DarkenOpponent() => DarknessOverlay.Darken(ChefSide.Opponent, 4f);

        [MenuItem(PlayerItem, true)]
        [MenuItem(OpponentItem, true)]
        private static bool OnlyInPlayMode() => Application.isPlaying;
    }
}
