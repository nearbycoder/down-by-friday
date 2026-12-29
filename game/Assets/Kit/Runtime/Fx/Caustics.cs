using UnityEngine;

namespace Kit
{
    /// <summary>Caustic light below (and thrown up beside) a water height, or everywhere for light through glass.</summary>
    [ExecuteAlways]
    public class Caustics : MonoBehaviour
    {
        [Tooltip("Off: the object's own height")] public bool FixedHeight; public float Height; public float Down = 6, Up = 2, Strength = 1, Pattern = .8f, Speed = .7f; [Tooltip("Metres round this object; 0 means everywhere")] public Vector2 Size; [Tooltip("Lay the pattern on everything in the box: light through glass")] public bool ThroughGlass;
        static readonly int A = Shader.PropertyToID("_KitWaterA"), B = Shader.PropertyToID("_KitWaterB"), Box = Shader.PropertyToID("_KitWaterBox");
        void OnEnable() => Apply(); void Update() => Apply(); void OnDisable() => Shader.SetGlobalVector(A, Vector4.zero);
        public void Apply() { var p = transform.position; Shader.SetGlobalVector(A, new Vector4(FixedHeight ? Height : p.y, Down, Up, Strength)); Shader.SetGlobalVector(B, new Vector4(Pattern, Speed, ThroughGlass ? 1 : 0, 0)); var s = Size == Vector2.zero ? new Vector2(1e5f, 1e5f) : Size * .5f; Shader.SetGlobalVector(Box, new Vector4(p.x - s.x, p.z - s.y, p.x + s.x, p.z + s.y)); }
    }
}
