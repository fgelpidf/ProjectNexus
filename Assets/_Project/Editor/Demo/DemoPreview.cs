using System.IO;
using ProjectNexus.World;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace ProjectNexus.EditorTools
{
    /// <summary>Editor renders of the demo viewpoints, to tune layout and light without building a player.</summary>
    public static class DemoPreview
    {
        private const string Output = "Artifacts/DemoPreview";
        private const int Frames = 24;

        public static void BuildAndRender()
        {
            DemoBuilder.Build();
            EditorSceneManager.OpenScene(DemoBuilder.ScenePath);
            Directory.CreateDirectory(Output);

            var camera = UnityEngine.Camera.main;
            var path = camera.GetComponent<CameraPath>();
            var target = new RenderTexture(1920, 1080, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            camera.targetTexture = target;
            foreach (var system in Object.FindObjectsByType<ParticleSystem>())
                system.Simulate(7.3f, false, true, true);

            for (var i = 0; i < path.ViewpointCount; i++)
            {
                path.Hold(i);
                // Volumetrics, temporal anti-aliasing and probes need several frames to settle.
                for (var frame = 0; frame < Frames; frame++)
                    camera.Render();

                RenderTexture.active = target;
                var image = new Texture2D(target.width, target.height, TextureFormat.RGB24, false);
                image.ReadPixels(new Rect(0, 0, target.width, target.height), 0, 0);
                image.Apply();
                File.WriteAllBytes($"{Output}/view{i + 1}.png", image.EncodeToPNG());
                Object.DestroyImmediate(image);
                RenderTexture.active = null;
            }

            camera.targetTexture = null;
            target.Release();
            Debug.Log($"[PROJECT NEXUS] Demo preview written to {Output}.");
        }
    }
}
