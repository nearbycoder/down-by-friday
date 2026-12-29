using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace Kit
{
    /// <summary>
    /// Numbers that jump off things. Popups.Add("coins", worldPosition, 12) — calls with the same key within a moment become one growing number, and there are never more than Most on screen.
    /// </summary>
    public static class Popups
    {
        class P { public Label L; public string Key; public double Sum; public Vector3 At; public bool World; public float Age, Life, Size, X, Vx; public Color C; public string Before, After; public Spring S; public float Room; }
        public static int Most = 24; /// <summary>Seconds in which the same key adds up.</summary>
        public static float Merge = .35f; /// <summary>The camera that sees the world; Camera.main when empty.</summary>
        public static Camera Eye; static readonly List<P> live = new(); static readonly Stack<P> spare = new(); static VisualElement layer; static int turn;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)] static void Reset() { live.Clear(); spare.Clear(); layer = null; Eye = null; }
        /// <summary>size 1 is normal; it also grows by itself as the sum grows. `before` could be "+", `after` a unit.</summary>
        public static void Add(string key, Vector3 world, double amount, Color? color = null, float size = 1, string before = "+", string after = "") => Put(key, world, true, amount, color ?? Color.white, size, before, after);
        /// <summary>The same at a place on screen, in pixels like Play.Pos.</summary>
        public static void AddAt(string key, Vector2 screen, double amount, Color? color = null, float size = 1, string before = "+", string after = "") => Put(key, screen, false, amount, color ?? Color.white, size, before, after);
        /// <summary>A word: "PERFECT". It never merges.</summary>
        public static void Say(string text, Vector3 world, Color? color = null, float size = 1.2f) => Put(null, world, true, double.NaN, color ?? Color.white, size, text, "");
        static void Put(string key, Vector3 at, bool world, double n, Color c, float size, string before, string after)
        {
            if (layer == null || layer.panel == null) { layer = new VisualElement { name = "popups", pickingMode = PickingMode.Ignore }.Fill(); Ui.Root.Insert(0, layer); Host.LateTick -= Frame; Host.LateTick += Frame; }
            if (key != null) for (int i = live.Count - 1; i >= 0; i--) { var o = live[i]; if (o.Key == key && o.Age < Merge && o.World == world) { o.Sum = Big.Add(o.Sum, n); o.At = Vector3.Lerp(o.At, at, .35f); o.Age = Mathf.Min(o.Age, .12f); o.Size = Mathf.Min(size * 2, o.Size + .035f); o.S.Punch(.12f); o.L.text = o.Before + Big.Text(o.Sum, 1) + o.After; return; } }
            P p; if (live.Count >= Most) { p = live[0]; live.RemoveAt(0); } else if (spare.Count > 0) p = spare.Pop(); else p = new P { L = Ui.Text("", "kit-pop") }; if (p.L.parent == null) layer.Add(p.L); p.L.See(true); p.Key = key; p.Sum = double.IsNaN(n) ? 0 : n; p.At = at; p.World = world; p.Age = 0; p.Life = double.IsNaN(n) ? 1.3f : .95f; p.Size = size; p.C = c; p.Before = before; p.After = after; p.X = 0; p.Vx = ((turn++ * 37 % 21) - 10) * 3; p.S = new Spring(.3f, 5, .35f) { Goal = 1 }; p.L.style.color = c; p.L.text = double.IsNaN(n) ? before : before + Big.Text(n, 1) + after; p.L.style.fontSize = 24; live.Add(p);
        }
        static void Frame()
        {
            float dt = Mathf.Min(.05f, Time.unscaledDeltaTime); var cam = Eye ? Eye : Camera.main; bool calm = Settings.Now.ReducedMotion; for (int i = live.Count - 1; i >= 0; i--)
            {
                var p = live[i]; p.Age += dt; if (p.Age > p.Life) { p.L.See(false); live.RemoveAt(i); spare.Push(p); continue; } Vector3 s = p.At; if (p.World) { if (!cam) continue; s = cam.WorldToScreenPoint(p.At); if (s.z < 0) { p.L.style.opacity = 0; continue; } } p.X += p.Vx * dt; float k = p.Age / p.Life, up = calm ? 10 : 70 * (1 - (1 - k) * (1 - k)), z = calm ? 1 : p.S.Go(dt); var at = Ui.FromScreen(s); p.L.style.translate = new Translate(new Length(at.x + (calm ? 0 : p.X)), new Length(at.y - up - 20)); p.L.style.scale = new Scale(new Vector3(z * p.Size, z * p.Size, 1)); p.L.style.opacity = k < .6f ? 1 : 1 - (k - .6f) / .4f; float w = p.L.layout.width; if (w > 0) p.L.style.marginLeft = -w / 2;
            }
        }
        public static int Alive => live.Count;
    }

    /// <summary>A label that counts to its value and gives a small jump when it grows. For money.</summary>
    public class Counter : Label
    {
        double shown, goal; Spring s = new(1, 5, .4f); string was; public Func<double, string> Say = v => Big.Text(v); public Counter() { pickingMode = PickingMode.Ignore; schedule.Execute(Go).Every(16); }
        public double Value { set { if (value > goal * 1.02 + 1) s.Punch(Mathf.Min(.12f, .04f)); if (value < goal) shown = Math.Min(shown, value); goal = value; } } public void Jump(double v) { goal = shown = v; }
        void Go() { double d = goal - shown; shown = Math.Abs(d) < Math.Max(.5, Math.Abs(goal) * 1e-4) ? goal : shown + d * .22; var t = Say(shown); if (t != was) text = was = t; s.Goal = 1; float k = s.Go(1 / 60f); if (Mathf.Abs(k - 1) > .001f || style.scale.value.value.x != 1) style.scale = new Scale(Vector3.one * (Mathf.Abs(k - 1) < .001f ? 1 : k)); }
    }
}
