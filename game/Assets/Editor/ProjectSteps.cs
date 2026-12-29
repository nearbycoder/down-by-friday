using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Kit.EditorTools;

namespace DBF.EditorTools
{
    /// <summary>What this game wants done to the project, after the kit's own setup: models, surfaces, the one scene.</summary>
    public static class ProjectSteps
    {
        [SetupStep(10)] public static void Art() { SurfacePack.All(); ModelBake.All(); }
        [SetupStep(20)] public static void MainScene()
        {
            const string at = "Assets/Scenes/Main.unity"; Directory.CreateDirectory("Assets/Scenes"); var s = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var c = new GameObject("Camera") { tag = "MainCamera" }; var cam = c.AddComponent<Camera>(); cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(.12f, .14f, .13f); c.AddComponent<AudioListener>(); new GameObject("Game").AddComponent<DBF.Game.Game>();
            EditorSceneManager.SaveScene(s, at); EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(at, true) };
        }
    }
}
