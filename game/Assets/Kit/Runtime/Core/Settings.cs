using System;
using UnityEngine;
#if UNITY_WEBGL && !UNITY_EDITOR
using System.Runtime.InteropServices;
#endif

namespace Kit
{
    /// <summary>What the player chose. Kept apart from the game save, so that starting over does not turn the music back on.</summary>
    [Serializable]
    public class SettingsData
    {
        public float Master = 1, Music = .7f, Sfx = .85f, Ambience = .8f, TextSize = 1, Shake = 1; public bool ReducedMotion, Flashes = true, Haptics = true, Symbols;
        /// <summary>-1 chooses by itself, 0 Low, 1 Medium, 2 High, 3 Ultra. The graphics part reads this.</summary>
        public int Quality = -1; public int Numbers;
    }
    public static class Settings
    {
        static SaveStore<SettingsData> store; static SettingsData d; public static event Action Changed;
        public static SettingsData Now { get { if (d == null) Load(); return d; } }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Reset() { d = null; store = null; Changed = null; }
        static void Load() { store = Saves.Open<SettingsData>("settings"); store.Repair = s => { s.Master = C(s.Master); s.Music = C(s.Music); s.Sfx = C(s.Sfx); s.Ambience = C(s.Ambience); s.Shake = C(s.Shake); s.TextSize = Mathf.Clamp(float.IsNaN(s.TextSize) ? 1 : s.TextSize, .8f, 1.6f); s.Quality = Mathf.Clamp(s.Quality, -1, 3); s.Numbers = Mathf.Clamp(s.Numbers, 0, 3); }; d = store.Load(); if (store.State == SaveState.New && Calm) d.ReducedMotion = true; Big.Style = (BigStyle)d.Numbers; }
        static float C(float v) => float.IsNaN(v) ? 1 : Mathf.Clamp01(v);
        /// <summary>Change values on Now, then call this.</summary>
        public static void Apply() { store.Repair(Now); Big.Style = (BigStyle)d.Numbers; store.Save(d); Changed?.Invoke(); }
        public static void Set(Action<SettingsData> change) { change(Now); Apply(); }
        /// <summary>How far things may move. Multiply camera kicks and swoops by it.</summary>
        public static float Motion => Now.ReducedMotion ? .15f : 1; public static bool Flashes => Now.Flashes && !Now.ReducedMotion;
        /// <summary>A short buzz on phones and gamepads, if the player likes that. strength 0 to 1.</summary>
        public static void Buzz(float strength = .4f, float seconds = .03f)
        {
            if (!Now.Haptics) return; Play.Rumble(strength, seconds);
#if UNITY_WEBGL && !UNITY_EDITOR
            KitBuzz((int)Mathf.Clamp(seconds * 1000 * (.5f + strength), 5, 80));
#elif UNITY_ANDROID && !UNITY_EDITOR
            try { vib ??= new AndroidJavaClass("com.unity3d.player.UnityPlayer").GetStatic<AndroidJavaObject>("currentActivity").Call<AndroidJavaObject>("getSystemService", "vibrator"); using var fx = new AndroidJavaClass("android.os.VibrationEffect").CallStatic<AndroidJavaObject>("createOneShot", (long)Mathf.Clamp(seconds * 1000, 5, 80), (int)Mathf.Clamp(strength * 255, 1, 255)); vib?.Call("vibrate", fx); } catch (Exception) { }
#endif
        }
#if UNITY_WEBGL && !UNITY_EDITOR
        [DllImport("__Internal")] static extern void KitBuzz(int ms); [DllImport("__Internal")] static extern int KitCalm(); static bool Calm => KitCalm() == 1;
#else
        static bool Calm => false;
#endif
#if UNITY_ANDROID && !UNITY_EDITOR
        static AndroidJavaObject vib;
#endif
    }
}
