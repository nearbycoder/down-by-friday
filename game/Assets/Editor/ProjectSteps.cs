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
            g.ApplyModifiedPropertiesWithoutUndo();
            // one sheet of film grain is used; ten would be sent
            const string post = "Assets/Settings/Kit/Lens.asset"; var from = AssetDatabase.LoadAssetAtPath<UnityEngine.Rendering.Universal.PostProcessData>("Packages/com.unity.render-pipelines.universal/Runtime/Data/PostProcessData.asset");
            if (from)
            {
                var own = AssetDatabase.LoadAssetAtPath<UnityEngine.Rendering.Universal.PostProcessData>(post); if (!own) { own = Object.Instantiate(from); AssetDatabase.CreateAsset(own, post); }
                var film = own.textures.filmGrainTex; for (int i = 1; i < film.Length; i++) film[i] = film[0]; EditorUtility.SetDirty(own);
                foreach (var id in AssetDatabase.FindAssets("t:UniversalRendererData", new[] { "Assets/Settings" })) { var d = AssetDatabase.LoadAssetAtPath<UnityEngine.Rendering.Universal.UniversalRendererData>(AssetDatabase.GUIDToAssetPath(id)); if (d && d.postProcessData) { d.postProcessData = own; EditorUtility.SetDirty(d); } }
            }
            AssetDatabase.SaveAssets();
        }
        [SetupStep(20)] public static void MainScene()
        {
            const string at = "Assets/Scenes/Main.unity"; Directory.CreateDirectory("Assets/Scenes"); var s = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var c = new GameObject("Camera") { tag = "MainCamera" }; var cam = c.AddComponent<Camera>(); cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(.12f, .14f, .13f); c.AddComponent<AudioListener>(); new GameObject("Game").AddComponent<DBF.Game.Game>();
            EditorSceneManager.SaveScene(s, at); EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(at, true) };
        }
    }
}
