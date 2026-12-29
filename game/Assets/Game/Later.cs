// The browser game's second helping: the music and the air of every town but the first come in a file of their own, while the first shed is coming down.
using System.Collections;
using UnityEngine;
#if UNITY_WEBGL
using UnityEngine.Networking;      // only there: Android asks for the internet as soon as any code could use it
#endif

namespace DBF.Game
{
    /// <summary>Everywhere else than on the web all of it is simply in Resources, and this only looks there.</summary>
    public static class Later
    {
        public const string File = "later.pack"; static AssetBundle pack;
        /// <summary>True while something that is missing may still arrive.</summary>
        public static bool Coming { get; private set; } = Application.platform == RuntimePlatform.WebGLPlayer;
        public static AudioClip Clip(string name)
        {
            var c = Resources.Load<AudioClip>("Audio/" + name); return c == null && pack != null && pack.Contains(name) ? pack.LoadAsset<AudioClip>(name) : c;
        }
#if UNITY_WEBGL
        public static IEnumerator Fetch()
        {
            if (!Coming || pack != null) { Coming = false; yield break; }
            yield return new WaitForSecondsRealtime(2);
            for (int go = 0; go < 4 && pack == null; go++)
            {
                if (go > 0) yield return new WaitForSecondsRealtime(6 * go);
                using var r = UnityWebRequestAssetBundle.GetAssetBundle(Application.streamingAssetsPath + "/" + File + "?v=" + Application.version); yield return r.SendWebRequest();
                if (r.result == UnityWebRequest.Result.Success) pack = DownloadHandlerAssetBundle.GetContent(r); else Debug.Log("LATER " + r.error);
            }
            Coming = false; Debug.Log(pack != null ? "LATER the other towns can be heard" : "LATER no music for the other towns this time");
        }
#else
        public static IEnumerator Fetch() { Coming = false; yield break; }
#endif
    }
}
