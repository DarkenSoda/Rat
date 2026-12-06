using UnityEditor;
using UnityEngine;

namespace RatGame.EditorTools
{
    /// <summary>
    /// Rat/Climbing/Make Selected Climbable: gives the selected furniture (it needs a collider) climbable faces on every
    /// side the rat can stand in front of, leading up onto its top, the way the level builder does for the cabinets.
    /// </summary>
    public static class ClimbableTools
    {
        [MenuItem("Rat/Climbing/Make Selected Climbable")]
        static void MakeSelectedClimbable()
        {
            foreach (var go in Selection.gameObjects)
                Debug.Log(GameplaySceneBuilder.MakeClimbable(go), go);
        }

        [MenuItem("Rat/Climbing/Add Hang Edge To Selected Shelf")]
        static void AddShelfEdge()
        {
            foreach (var go in Selection.gameObjects)
                Debug.Log(GameplaySceneBuilder.AddShelfEdge(go), go);
        }

        [MenuItem("Rat/Climbing/Add Fruit Stand Floors")]
        static void AddFruitStandFloors() => Debug.Log(GameplaySceneBuilder.AddFruitStandFloors());

        [MenuItem("Rat/Camera/Add Fridge Corner View")]
        static void AddFridgeCornerView() => Debug.Log(GameplaySceneBuilder.AddFridgeCornerView());

        [MenuItem("Rat/Climbing/Add Fruit Stand Floors", true)]
        [MenuItem("Rat/Camera/Add Fridge Corner View", true)]
        static bool NotPlaying() => !Application.isPlaying;

        [MenuItem("Rat/Climbing/Add Hang Edge To Selected Shelf", true)]
        [MenuItem("Rat/Climbing/Make Selected Climbable", true)]
        static bool CanMake() => !Application.isPlaying && Selection.gameObjects.Length > 0;
    }
}
