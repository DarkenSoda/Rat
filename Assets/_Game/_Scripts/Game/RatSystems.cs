using UnityEngine;

namespace RatGame
{
    /// <summary>
    /// Creates the systems that live for the whole session (SceneTransition, AudioManager) before the first scene loads,
    /// from the prefab at Resources/RatSystems. Any scene can be played straight from the Editor and still gets them,
    /// and there is never a second copy to clean up.
    /// </summary>
    public static class RatSystems
    {
        const string PrefabName = "RatSystems";

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Boot()
        {
            var prefab = Resources.Load<GameObject>(PrefabName);
            if (prefab == null)
            {
                Debug.LogError($"RatSystems: Resources/{PrefabName} is missing. Run Rat / UI / Build UI.");
                return;
            }
            var systems = Object.Instantiate(prefab);
            systems.name = PrefabName;
            Object.DontDestroyOnLoad(systems);
        }
    }
}
