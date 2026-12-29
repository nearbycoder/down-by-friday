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
        /// The materials of blocks, chips and birds are made while the game runs, so Unity cannot see that they are instanced and would leave those shader variants out.
        [SetupStep(5)] public static void KeepInstancing() { var g = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/GraphicsSettings.asset")[0]); g.FindProperty("m_InstancingStripping").intValue = 2; g.ApplyModifiedPropertiesWithoutUndo(); AssetDatabase.SaveAssets(); }
        /// This game paints with its own shaders and surfaces. The kit's own ones (and the sixteen maps they use) would only make the download bigger; the noise and the light shafts stay.
        [SetupStep(90)] public static void LeaveOut()
        {
            var r = AssetDatabase.LoadAssetAtPath<Kit.GfxRefs>("Assets/Kit/Resources/KitGfx.asset"); if (r) { r.Lit = r.Skin = r.Glass = r.Water = r.Sprite = r.Particle = r.Sky = r.Beam = null; r.Normals = r.ORMs = new Texture2D[0]; EditorUtility.SetDirty(r); }
            var g = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/GraphicsSettings.asset")[0]); var l = g.FindProperty("m_AlwaysIncludedShaders");
            for (int i = l.arraySize - 1; i >= 0; i--) { var s = l.GetArrayElementAtIndex(i).objectReferenceValue; var at = s ? AssetDatabase.GetAssetPath(s) : ""; if (!at.StartsWith("Assets/Kit/Shaders/") || at.EndsWith("KitShafts.shader")) continue; l.GetArrayElementAtIndex(i).objectReferenceValue = null; int n = l.arraySize; l.DeleteArrayElementAtIndex(i); if (l.arraySize == n) l.DeleteArrayElementAtIndex(i); }
            g.ApplyModifiedPropertiesWithoutUndo(); AssetDatabase.SaveAssets();
        }
        [SetupStep(20)] public static void MainScene()
        {
            const string at = "Assets/Scenes/Main.unity"; Directory.CreateDirectory("Assets/Scenes"); var s = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var c = new GameObject("Camera") { tag = "MainCamera" }; var cam = c.AddComponent<Camera>(); cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(.12f, .14f, .13f); c.AddComponent<AudioListener>(); new GameObject("Game").AddComponent<DBF.Game.Game>();
            EditorSceneManager.SaveScene(s, at); EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(at, true) };
        }
    }
}
