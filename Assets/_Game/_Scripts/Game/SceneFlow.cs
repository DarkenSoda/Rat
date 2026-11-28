namespace RatGame
{
    /// <summary>
    /// Scene names and the one piece of state carried between scenes (CONTROLS_AND_UI.md, "Screens").
    /// Title -> Main Menu -> RatMechanics. Play from the main menu shows the tutorial first; Retry does not.
    /// </summary>
    public static class SceneFlow
    {
        public const string Title = "Title";
        public const string MainMenu = "MainMenu";
        public const string Game = "RatMechanics";

        /// <summary>Set by Play on the main menu, read once by GameRun: the next run starts with the tutorial.</summary>
        public static bool PlayIntroOnNextRun;

        /// <summary>Quit is meaningless in a browser, so it is hidden there.</summary>
        public static bool CanQuit => UnityEngine.Application.platform != UnityEngine.RuntimePlatform.WebGLPlayer;

        public static void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            UnityEngine.Application.Quit();
#endif
        }
    }
}
