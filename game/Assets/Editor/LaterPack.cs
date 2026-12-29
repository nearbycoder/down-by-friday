// Takes the music of the later towns out of the first download of the browser game: see Later.cs.
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace DBF.EditorTools
{
    [InitializeOnLoad]
    public static class LaterPack
    {
        const string From = "Assets/Audio/Resources/Audio/", To = "Assets/Later/", Streaming = "Assets/StreamingAssets/";
        static LaterPack() { Kit.EditorTools.Build.AroundWeb = on => { if (on) Out(); else Back(); }; }
        static bool Late(string n) => n.StartsWith("mus_") && !n.StartsWith("mus_lane") || n.StartsWith("amb_") && n != "amb_allotment" && n != "amb_yard";
        static void Move(string a, string b) { foreach (var f in Directory.GetFiles(a, "*.ogg")) { string n = Path.GetFileName(f); if (a != From || Late(n)) { var e = AssetDatabase.MoveAsset(a + n, b + n); if (e != "") throw new System.Exception(e); } } }
        static void Out()
        {
            if (!AssetDatabase.IsValidFolder("Assets/Later")) AssetDatabase.CreateFolder("Assets", "Later"); Move(From, To); var all = Directory.GetFiles(To, "*.ogg").Select(f => To + Path.GetFileName(f)).ToArray();
            string tmp = "Temp/later"; Directory.CreateDirectory(tmp); Directory.CreateDirectory(Streaming);
            var m = BuildPipeline.BuildAssetBundles(tmp, new[] { new AssetBundleBuild { assetBundleName = DBF.Game.Later.File, assetNames = all, addressableNames = all.Select(Path.GetFileNameWithoutExtension).ToArray() } }, BuildAssetBundleOptions.UncompressedAssetBundle, BuildTarget.WebGL);
            if (m == null) throw new System.Exception("no pack for later"); File.Copy($"{tmp}/{DBF.Game.Later.File}", Streaming + DBF.Game.Later.File, true); AssetDatabase.Refresh(); Debug.Log($"BUILD {all.Length} sounds of later towns in a pack of {new FileInfo(Streaming + DBF.Game.Later.File).Length / 1e6:0.0} MB");
        }
        static void Back() { if (Directory.Exists(To)) Move(To, From); AssetDatabase.DeleteAsset("Assets/Later"); AssetDatabase.DeleteAsset(Streaming + DBF.Game.Later.File); }
    }
}
