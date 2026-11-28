#if UNITY_EDITOR
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace RatGame.EditorTools
{
    /// <summary>
    /// Tags the open scene's gameplay lamps for stealth. Every active, shadow-casting spot light under the light rig
    /// ("Night_Light") gets a <see cref="StealthLight"/>; the rig's other active lights (moonlight, fills) become fill
    /// lights that dim during a visit. A "StealthLighting" object holds both lists. Safe to run again: existing
    /// components and their tuned values stay. Supports Undo; the scene is marked dirty but not saved.
    /// </summary>
    public static class StealthLightSetup
    {
        const string RigName = "Night_Light";
        const string ManagerName = "StealthLighting";

        [MenuItem("Rat/Stealth/Set Up Stealth Lights")]
        public static void Run()
        {
            var rig = GameObject.Find(RigName);
            if (rig == null)
            {
                Debug.LogError($"[StealthLightSetup] No active \"{RigName}\" object in the open scene.");
                return;
            }

            Undo.SetCurrentGroupName("Set Up Stealth Lights");
            int group = Undo.GetCurrentGroup();

            var lamps = rig.GetComponentsInChildren<Light>(false)
                .Where(l => l.enabled && l.type == LightType.Spot && l.shadows != LightShadows.None)
                .ToList();
            var fills = rig.GetComponentsInChildren<Light>(false)
                .Where(l => l.enabled && !lamps.Contains(l))
                .ToList();

            foreach (var lamp in lamps)
                if (lamp.GetComponent<StealthLight>() == null) Undo.AddComponent<StealthLight>(lamp.gameObject);

            var managerGo = GameObject.Find(ManagerName);
            if (managerGo == null)
            {
                managerGo = new GameObject(ManagerName);
                Undo.RegisterCreatedObjectUndo(managerGo, "Create StealthLighting");
            }
            var manager = managerGo.GetComponent<StealthLighting>();
            if (manager == null) manager = Undo.AddComponent<StealthLighting>(managerGo);

            Undo.RecordObject(manager, "Fill StealthLighting");
            manager.lights = lamps.Select(l => l.GetComponent<StealthLight>()).ToList();
            manager.fillLights = fills;
            EditorUtility.SetDirty(manager);

            Undo.CollapseUndoOperations(group);
            EditorSceneManager.MarkSceneDirty(managerGo.scene);
            Selection.activeGameObject = managerGo;

            Debug.Log($"[StealthLightSetup] {lamps.Count} stealth lamps: {string.Join(", ", lamps.Select(l => l.name))}. " +
                      $"{fills.Count} fill lights: {string.Join(", ", fills.Select(l => l.name))}. Save the scene to keep it.");
        }
    }
}
#endif
