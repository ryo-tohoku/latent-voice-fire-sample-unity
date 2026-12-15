// Adds the Latent Voice object to the campfire scene once the SDK is in the project, using the SDK's own menu item
// (GameObject > Latent Voice > Latent Voice). The scene in this repository doesn't hold it. Save the scene afterwards.
using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

[InitializeOnLoad]
static class AddLatentVoiceToFireScene
{
    const string Scene = "Assets/Fire/Fire.unity";
    const string Menu = "GameObject/Latent Voice/Latent Voice";

    static AddLatentVoiceToFireScene()
    {
        if (UnityEngine.Application.isBatchMode) return;
        EditorApplication.update += Tick;
        EditorSceneManager.sceneOpened += (scene, mode) => AddIfMissing();
    }

    static void Tick()
    {
        if (EditorApplication.isCompiling || EditorApplication.isUpdating) return;
        EditorApplication.update -= Tick;
        AddIfMissing();
    }

    static void AddIfMissing()
    {
        Type runner = AppDomain.CurrentDomain.GetAssemblies()
            .Select(assembly => assembly.GetType("Latent.VoiceRunner", false)).FirstOrDefault(type => type != null);
        if (runner == null || SceneManager.GetActiveScene().path != Scene) return;
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        if (Object.FindFirstObjectByType(runner, UnityEngine.FindObjectsInactive.Include) != null) return;
        EditorApplication.ExecuteMenuItem(Menu);
        KeepPauseForWind();
    }

    // ウィンドー (the held command) waits one second of silence before it ends, so a short breath before ブロウ doesn't end it.
    // It is the Voice Engine Host's "Held commands" entry; the same fields are in its Inspector.
    static void KeepPauseForWind()
    {
        Type hostType = AppDomain.CurrentDomain.GetAssemblies()
            .Select(assembly => assembly.GetType("Latent.VoiceEngineHost", false)).FirstOrDefault(type => type != null);
        Object host = hostType == null ? null : Object.FindFirstObjectByType(hostType, UnityEngine.FindObjectsInactive.Include);
        SerializedProperty list = host == null ? null : new SerializedObject(host).FindProperty("_heldCommandSettings");
        if (list == null) return;
        list.arraySize++;
        SerializedProperty entry = list.GetArrayElementAtIndex(list.arraySize - 1);
        entry.FindPropertyRelative("startWord").stringValue = "ウィンドー";
        entry.FindPropertyRelative("silenceSeconds").floatValue = 1f;
        entry.FindPropertyRelative("limitSeconds").floatValue = 6f;
        list.serializedObject.ApplyModifiedPropertiesWithoutUndo();
    }
}
