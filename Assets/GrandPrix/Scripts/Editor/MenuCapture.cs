using System.Collections;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace GrandPrix.EditorTools
{
    /// <summary>
    /// Saves the current screen as a colour PNG and a matching greyscale PNG, at any phone or tablet size.
    /// Works in Play mode and does not change the Game view.
    /// </summary>
    public static class MenuCapture
    {
        public static string Folder => Path.GetFullPath(Path.Combine(Application.dataPath, "../Captures/Review"));

        [MenuItem("Grand Prix/Capture current screen")]
        static void CaptureMenu()
        {
            var manager = Object.FindFirstObjectByType<ScreenManager>();
            if (!Application.isPlaying || !manager || !manager.Current) { Debug.LogWarning("Enter Play mode in the GrandPrix scene first."); return; }
            Shot(manager.Current.name.Replace("Screen - ", "").Replace(' ', '-').ToLowerInvariant(), 1920, 1080);
        }

        public static void Shot(string name, int width, int height)
        {
            var manager = Object.FindFirstObjectByType<ScreenManager>();
            manager.StartCoroutine(Run(manager, name, width, height));
        }

        static IEnumerator Run(ScreenManager manager, string name, int width, int height)
        {
            var canvas = manager.GetComponentInParent<Canvas>().rootCanvas;
            bool track = manager.Current && manager.Current.ShowsTrack;
            GameObject go = null;
            Camera cam = track ? manager.Race.world.view : null;
            if (!track)
            {
                go = new GameObject("Capture camera") { hideFlags = HideFlags.DontSave };
                // Far from the car stage, so only the menu is in view.
                go.transform.position = new Vector3(0, 500, 0);
                cam = go.AddComponent<Camera>();
                cam.orthographic = true;
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = Palette.Cream;
                cam.allowHDR = false;
                cam.farClipPlane = 50;
            }
            var rt = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
            cam.targetTexture = rt;
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = cam;
            canvas.planeDistance = track ? .5f : 10;
            // Give the layout, the car camera and the text a few frames to settle at the new size.
            for (int i = 0; i < 6; i++) yield return null;
            Canvas.ForceUpdateCanvases();
            cam.Render();

            var tex = new Texture2D(width, height, TextureFormat.RGB24, false);
            var old = RenderTexture.active;
            RenderTexture.active = rt;
            tex.ReadPixels(new Rect(0, 0, width, height), 0, 0);
            RenderTexture.active = old;
            Directory.CreateDirectory(Folder);
            File.WriteAllBytes(Path.Combine(Folder, name + "-colour.png"), tex.EncodeToPNG());
            var pixels = tex.GetPixels32();
            for (int i = 0; i < pixels.Length; i++)
            {
                byte v = (byte)Mathf.RoundToInt(pixels[i].r * .299f + pixels[i].g * .587f + pixels[i].b * .114f);
                pixels[i] = new Color32(v, v, v, 255);
            }
            tex.SetPixels32(pixels);
            File.WriteAllBytes(Path.Combine(Folder, name + "-greyscale.png"), tex.EncodeToPNG());

            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.worldCamera = null;
            cam.targetTexture = null;
            Object.Destroy(tex);
            rt.Release();
            Object.Destroy(rt);
            if (go) Object.Destroy(go);
            Debug.Log("Saved " + name + " to " + Folder);
        }
    }
}
