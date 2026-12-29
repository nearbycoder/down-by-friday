using System;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEngine;

namespace DBF.EditorTools
{
    /// <summary>
    /// One editor that stays open and does what it is told, so that a picture does not cost a whole editor start.
    /// tools/labd.sh start | run Type.Method [arguments] | stop. Orders lie in LabOrders/in, answers in LabOrders/out next to Assets. Only when started with -labServer.
    /// </summary>
    [InitializeOnLoad]
    public static class LabServer
    {
        /// <summary>Arguments of the order being done; the labs look here before the command line.</summary>
        public static string[] Args => args.Length > 0 ? args : Environment.GetCommandLineArgs();
        static string[] args = new string[0]; static double next; static string Dir => Path.GetDirectoryName(Application.dataPath) + "/LabOrders";
        static LabServer() { if (Array.IndexOf(Environment.GetCommandLineArgs(), "-labServer") < 0) return; Directory.CreateDirectory(Dir + "/in"); Directory.CreateDirectory(Dir + "/out"); EditorApplication.update += Look; }
        public static void Start() => Debug.Log("LAB server is up");
        static void Look()
        {
            if (EditorApplication.timeSinceStartup < next || EditorApplication.isCompiling || EditorApplication.isUpdating || EditorApplication.isPlayingOrWillChangePlaymode) return; next = EditorApplication.timeSinceStartup + .2;
            File.WriteAllText(Dir + "/alive", DateTime.Now.ToString("HH:mm:ss")); var f = Directory.GetFiles(Dir + "/in", "*.txt").OrderBy(x => x, StringComparer.Ordinal).FirstOrDefault(); if (f == null) return; var lines = File.ReadAllLines(f).Where(l => l.Length > 0).ToArray(); var id = Path.GetFileNameWithoutExtension(f);
            if (lines[0] == "refresh") { if (!SessionState.GetBool("lab" + id, false)) { SessionState.SetBool("lab" + id, true); AssetDatabase.Refresh(); return; } Done(f, id, EditorUtility.scriptCompilationFailed ? "failed: scripts have errors" : "ok"); return; }
            if (lines[0] == "quit") { Done(f, id, "ok"); EditorApplication.Exit(0); return; }
            var log = new System.Text.StringBuilder(); void Hear(string m, string s, LogType t) { if (t == LogType.Error || t == LogType.Exception || m.StartsWith("SHOT") || m.StartsWith("LAB") || m.StartsWith("BUILD") || m.StartsWith("KIT") || m.StartsWith("UILAB")) log.AppendLine((t == LogType.Exception || t == LogType.Error ? "ERROR " : "") + m + (t == LogType.Exception ? "\n" + s : "")); }
            string end = "ok"; Application.logMessageReceived += Hear; args = new[] { "lab" }.Concat(lines.Skip(1)).ToArray();
            try { int k = lines[0].LastIndexOf('.'); var type = AppDomain.CurrentDomain.GetAssemblies().Select(a => a.GetType(lines[0].Substring(0, k))).First(t => t != null); type.GetMethod(lines[0].Substring(k + 1), BindingFlags.Static | BindingFlags.Public).Invoke(null, null); }
            catch (Exception e) { end = "failed: " + (e.InnerException ?? e); }
            Application.logMessageReceived -= Hear; args = new string[0]; Done(f, id, log + end);
        }
        static void Done(string f, string id, string text) { File.Delete(f); File.WriteAllText(Dir + "/out/" + id + ".tmp", text + "\n"); File.Move(Dir + "/out/" + id + ".tmp", Dir + "/out/" + id + ".txt"); }
    }
}
