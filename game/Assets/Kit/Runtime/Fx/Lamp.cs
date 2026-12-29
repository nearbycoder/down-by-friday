using System.Collections.Generic;
using UnityEngine;

namespace Kit
{
    /// <summary>Put on a point light: the air round it glows in the fog, and it can flicker. The eight nearest are drawn.</summary>
    [ExecuteAlways, RequireComponent(typeof(Light))]
    public class Lamp : MonoBehaviour
    {
        static readonly List<Lamp> all = new(); static readonly Vector4[] P = new Vector4[8], C = new Vector4[8]; public float Air = 1, Reach = 6; [Range(0, 1)] public float Flicker; Light l; float full = -1; float seed;
        void OnEnable() { l = GetComponent<Light>(); all.Add(this); seed = transform.position.x * 3.7f + transform.position.z; } void OnDisable() => all.Remove(this);
        void Update() { if (!Application.isPlaying || Flicker <= 0) return; if (full < 0) full = l.intensity; l.intensity = full * (1 - Flicker * .5f + Flicker * (Mathf.PerlinNoise(Time.time * 7, seed) - .3f)); }
        internal static void Push(Camera c) { var p = c.transform.position; all.Sort((a, b) => (a.transform.position - p).sqrMagnitude.CompareTo((b.transform.position - p).sqrMagnitude)); int n = 0; foreach (var a in all) { if (n == 8) break; if (!a.l || !a.l.enabled || a.Air <= 0) continue; P[n] = a.transform.position; P[n].w = a.Reach; C[n] = a.l.color.linear * (a.l.intensity * a.Air); n++; } Shader.SetGlobalVectorArray("_KitLampP", P); Shader.SetGlobalVectorArray("_KitLampC", C); Shader.SetGlobalFloat("_KitLamps", n); }
    }
}
