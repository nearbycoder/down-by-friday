using System.IO;
using UnityEditor;
using UnityEngine;

namespace Kit
{
    /// <summary>The same checks as tools/balance.sh --tests, but inside Unity and with JsonUtility, which is what the game saves with: tools/unity.sh Kit.CoreCheck.Run</summary>
    public static class CoreCheck
    {
        [MenuItem("Kit/Check core")]
        public static void Run()
        {
            var bad = CoreTests.Run(Path.GetFullPath("Temp"), out int n, s => JsonUtility.ToJson(s), j => JsonUtility.FromJson<CoreTests.Sample>(j)); foreach (var b in bad) Debug.Log("TEST wrong " + b); var r = new Rng(9); r.Next(); var q = JsonUtility.FromJson<Rng>(JsonUtility.ToJson(r)); bool rng = q.Next() == r.Next();
            var s = new Spring(0, 4, .3f) { Goal = 1 }; float top = 0; for (int i = 0; i < 300; i++) top = Mathf.Max(top, s.Go(1 / 60f)); var c = new Spring(0, 4, .3f) { Goal = 1 }; for (int i = 0; i < 50; i++) c.Go(.1f); bool spring = top > 1.2f && top < 1.6f && Mathf.Abs(s - 1) < .001f && Mathf.Abs(c - 1) < .001f; var a = new Spring(0, 2, .4f) { Goal = 1 }; var b2 = a; for (int i = 0; i < 6; i++) a.Go(.04f); b2.Go(.24f); bool same = Mathf.Abs(a - b2) < .001f; var d = new Spring(0, 3, 1) { Goal = 1 }; float over = 0; for (int i = 0; i < 200; i++) over = Mathf.Max(over, d.Go(.02f)); bool calm = over < 1.0001f && over > .999f;
            Debug.Log($"TEST core {n} checks, {bad.Count} wrong, rng in save {rng}, spring {spring} (top {top:0.00}), frame rate free {same}, no overshoot {calm}"); if (Application.isBatchMode && (bad.Count > 0 || !rng || !spring || !same || !calm)) EditorApplication.Exit(1);
        }
    }
}
