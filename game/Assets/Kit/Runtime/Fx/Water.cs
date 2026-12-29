using UnityEngine;

namespace Kit
{
    /// <summary>A sheet of water with reflection, caustics and rings. Water.Make(size, height) or Water.Side(width, depth, height) for a 2D game.</summary>
    [ExecuteAlways]
    public class Water : MonoBehaviour
    {
        static readonly Vector4[] rings = new Vector4[16]; static int next; static readonly int R = Shader.PropertyToID("_KitRipples"); public Material Mat; public PlanarReflection Mirror; public Caustics Light;
        public static Water Make(Vector2 size, Vector3 at, int cells = 1)
        {
            var g = new GameObject("Water") { layer = 4 }; g.transform.position = at; g.AddComponent<MeshFilter>().sharedMesh = Shapes.Sheet(size, cells); var r = g.AddComponent<MeshRenderer>(); r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; var w = g.AddComponent<Water>(); r.sharedMaterial = w.Mat = new Material(Gfx.Refs.Water) { name = "Water" }; w.Mirror = g.AddComponent<PlanarReflection>(); w.Light = g.AddComponent<Caustics>(); w.Light.Size = size; w.Light.Apply(); return w;
        }
        /// <summary>Water seen from the side: a sheet that faces the camera, its top edge at the given height.</summary>
        public static Water Side(float width, float depth, Vector3 top)
        {
            var g = new GameObject("Water") { layer = 4 }; g.transform.position = top; g.AddComponent<MeshFilter>().sharedMesh = Shapes.Card(width, depth, new Vector2(.5f, 1)); var r = g.AddComponent<MeshRenderer>(); r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; var w = g.AddComponent<Water>(); r.sharedMaterial = w.Mat = new Material(Gfx.Refs.Water) { name = "Water" }; w.Mat.SetFloat("_Side", 1); w.Mirror = g.AddComponent<PlanarReflection>(); w.Light = g.AddComponent<Caustics>(); w.Light.Size = new Vector2(width, 1e4f); w.Light.Down = depth; w.Light.Apply(); return w;
        }
        /// <summary>Starts a ring where something touched the water. Strength about .3 for a drop, 1.5 for a boulder.</summary>
        public static void Splash(Vector3 at, float strength = .6f) { rings[next] = new Vector4(at.x, at.z, 0, strength); next = (next + 1) % 16; Shader.SetGlobalVectorArray(R, rings); }
        void OnEnable() => Shader.SetGlobalVectorArray(R, rings);
        void Update() { if (!Application.isPlaying) return; bool any = false; for (int i = 0; i < 16; i++) if (rings[i].w > 0) { rings[i].z += Time.deltaTime * .45f; if (rings[i].z >= 1) rings[i].w = 0; any = true; } if (any) Shader.SetGlobalVectorArray(R, rings); }
    }
}
