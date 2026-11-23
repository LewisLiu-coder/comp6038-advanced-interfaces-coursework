#if UNITY_EDITOR_OSX
using UnityEditor;
using UnityEditor.XR.VisionOS;
using UnityEngine;

internal static class VisionOSWorkflow
{
    [MenuItem("Tools/Talk to the Room/Vision Pro/Play to Device")]
    internal static void UsePlayToDevice()
    {
        if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.VisionOS)
        {
            EditorUtility.DisplayDialog("Play to Device", "Switch to the visionOS build profile first.", "OK");
            return;
        }

        SetMode(VisionOSSettings.AppMode.RealityKit);
        EditorApplication.ExecuteMenuItem("Window/Play To Device/Play To Device");
    }

    [MenuItem("Tools/Talk to the Room/Vision Pro/Xcode (Metal)")]
    internal static void UseXcode()
    {
        SetMode(VisionOSSettings.AppMode.Metal);
        PlayerSettings.VisionOS.sdkVersion = VisionOSSdkVersion.Device;
        AssetDatabase.SaveAssets();
    }

    [MenuItem("Tools/Talk to the Room/Vision Pro/Play to Device", true)]
    [MenuItem("Tools/Talk to the Room/Vision Pro/Xcode (Metal)", true)]
    private static bool CanChangeMode() => !EditorApplication.isPlayingOrWillChangePlaymode;

    private static void SetMode(VisionOSSettings.AppMode mode)
    {
        var settings = VisionOSSettings.currentSettings;
        if (settings == null)
        {
            Debug.LogError("The Apple visionOS XR settings asset is missing.");
            return;
        }

        if (settings.appMode == mode)
            return;

        Undo.RecordObject(settings, "Change visionOS App Mode");
        settings.appMode = mode;
        EditorUtility.SetDirty(settings);
        AssetDatabase.SaveAssetIfDirty(settings);
    }
}
#endif
