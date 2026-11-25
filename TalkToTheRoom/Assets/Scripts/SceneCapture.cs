// AI-GENERATED STARTING POINT (Claude, Anthropic) - keep this label for the COMP6038 AI-use disclosure.
// Reviewed and modified by: [your name], [date]
//
// Renders a Unity camera to a texture and returns it as a base64 JPEG string, optionally saving the file.

using System;
using System.IO;
using UnityEngine;

public class SceneCapture : MonoBehaviour
{
    [Header("Cameras (child cameras of the 'User' object)")]
    public Camera frontCamera;
    public Camera rearCamera;          // optional: used for questions like "What is behind me?"

    [Header("Image settings")]
    public int width = 1024;
    public int height = 768;
    [Range(1, 100)] public int jpgQuality = 85;

    [Tooltip("Layers visible during play but omitted from question images.")]
    [SerializeField] private LayerMask previewOnlyLayers;

    public string Capture(Camera cam, string savePath = null)
    {
        if (cam == null) throw new ArgumentNullException(nameof(cam));

        var rt = new RenderTexture(width, height, 24);
        var previousTarget = cam.targetTexture;
        var previousActive = RenderTexture.active;

        int previousCullingMask = cam.cullingMask;
        Texture2D tex = null;
        byte[] jpg;
        try
        {
            cam.cullingMask = previousCullingMask & ~previewOnlyLayers.value;
            cam.targetTexture = rt;
            cam.Render();                  // works even if the camera component is disabled

            RenderTexture.active = rt;
            tex = new Texture2D(width, height, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, width, height), 0, 0);
            tex.Apply();
            jpg = tex.EncodeToJPG(jpgQuality);
        }
        finally
        {
            cam.cullingMask = previousCullingMask;
            cam.targetTexture = previousTarget;
            RenderTexture.active = previousActive;
            Destroy(tex);
            rt.Release();
            Destroy(rt);
        }

        if (!string.IsNullOrEmpty(savePath))
        {
            Directory.CreateDirectory(Path.GetDirectoryName(savePath));
            File.WriteAllBytes(savePath, jpg);
        }

        return Convert.ToBase64String(jpg);
    }
}
