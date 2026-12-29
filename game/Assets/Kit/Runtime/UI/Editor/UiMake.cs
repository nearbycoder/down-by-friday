using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace Kit
{
    /// <summary>Makes the panel asset that player builds need so that the UI shaders are included. Already in the kit; run again only if it is lost: tools/unity.sh Kit.UiMake.Run</summary>
    public static class UiMake
    {
        [MenuItem("Kit/Make UI panel asset")]
        public static void Run() { const string p = "Assets/Kit/Runtime/UI/Resources/Kit/KitPanel.asset"; if (AssetDatabase.LoadAssetAtPath<PanelSettings>(p)) { Debug.Log("TEST panel is there"); return; } var a = ScriptableObject.CreateInstance<PanelSettings>(); a.themeStyleSheet = AssetDatabase.LoadAssetAtPath<ThemeStyleSheet>("Assets/Kit/Runtime/UI/Resources/Kit/KitTheme.tss"); a.scaleMode = PanelScaleMode.ConstantPixelSize; AssetDatabase.CreateAsset(a, p); AssetDatabase.SaveAssets(); Debug.Log("TEST panel made, theme " + (a.themeStyleSheet != null)); }
    }
}
