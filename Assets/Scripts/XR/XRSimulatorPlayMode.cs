#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.XR;
using UnityEngine.XR.Interaction.Toolkit.Inputs.Simulation;

internal static class XRSimulatorPlayMode
{
    private const string SimulatorPrefabGuid = "18ddb545287c546e19cc77dc9fbb2189";
    private static readonly List<XRDisplaySubsystem> Displays = new List<XRDisplaySubsystem>();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Register()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (scene.path != "Assets/Scenes/Start.unity" && scene.path != "Assets/Scenes/VR_Test.unity")
            return;

        if (XRDeviceSimulator.instance != null || XRInteractionSimulator.instance != null)
            return;

        SubsystemManager.GetSubsystems(Displays);
        foreach (var display in Displays)
        {
            if (display.running)
                return;
        }

        var prefabPath = AssetDatabase.GUIDToAssetPath(SimulatorPrefabGuid);
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
        if (prefab == null)
        {
            Debug.LogWarning("XR Device Simulator prefab is missing.");
            return;
        }

        var simulator = Object.Instantiate(prefab);
        simulator.name = prefab.name;
        SceneManager.MoveGameObjectToScene(simulator, scene);
    }
}
#endif
