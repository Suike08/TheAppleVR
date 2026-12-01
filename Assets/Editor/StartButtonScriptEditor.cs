using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(StartButtonScript))]
public class StartButtonScriptEditor : Editor
{
    public override void OnInspectorGUI()
    {
        serializedObject.Update();
        SerializedProperty nextScene = serializedObject.FindProperty(nameof(StartButtonScript.nextSceneName));
        string[] scenePaths = EditorBuildSettings.scenes
            .Where(scene => scene.enabled && AssetDatabase.LoadAssetAtPath<SceneAsset>(scene.path) != null)
            .Select(scene => scene.path)
            .ToArray();

        string currentScene = nextScene.stringValue;
        int currentIndex = Array.IndexOf(scenePaths, currentScene);
        if (currentIndex < 0 && !string.IsNullOrEmpty(currentScene))
        {
            string[] matchingPaths = scenePaths
                .Where(path => Path.GetFileNameWithoutExtension(path) == currentScene)
                .ToArray();
            if (matchingPaths.Length == 1)
                currentIndex = Array.IndexOf(scenePaths, matchingPaths[0]);
        }

        int selectedIndex = EditorGUILayout.Popup("Next Scene", currentIndex + 1,
            new[] { "None" }.Concat(scenePaths).ToArray());
        if (selectedIndex != currentIndex + 1)
            nextScene.stringValue = selectedIndex == 0 ? string.Empty : scenePaths[selectedIndex - 1];

        if (currentIndex < 0 && !string.IsNullOrEmpty(currentScene))
            EditorGUILayout.HelpBox($"'{currentScene}' is unavailable in the build's scene list.", MessageType.Warning);

        serializedObject.ApplyModifiedProperties();
    }
}
