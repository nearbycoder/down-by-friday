using System.Collections.Generic;
using UnityEngine;

namespace Kit
{
    /// <summary>What a .katlas becomes: every sprite by name, and the material they share.   renderer.sprite = bank["toad"];   renderer.sprite = bank.Frame("lamp", Time.time * 12);</summary>
    public class SpriteBank : ScriptableObject
    {
        public Sprite[] sprites; public Material material; Dictionary<string, Sprite> map; readonly Dictionary<string, int> counts = new();
        public Sprite this[string name] { get { if (map == null) { map = new(); foreach (var s in sprites) map[s.name] = s; } return map.TryGetValue(name, out var r) ? r : null; } }
        /// <summary>A frame of an animation rendered as name_0, name_1 ... (it loops). lit picks the path-traced version.</summary>
        public Sprite Frame(string name, float t, bool lit = false)
        {
            var end = lit ? "_lit" : ""; if (!counts.TryGetValue(name, out int n)) { while (this[name + "_" + n] != null) n++; counts[name] = n; } if (n == 0) return this[name + end]; int k = (int)Mathf.Floor(t) % n; return this[name + "_" + (k < 0 ? k + n : k) + end];
        }
    }
}
