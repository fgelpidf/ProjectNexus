using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

namespace ProjectNexus.EditorTools
{
    /// <summary>Creates HDRP lights in physical units and the volume profiles that frame them.</summary>
    public static class LightingUtil
    {
        /// <summary>Fixed camera exposure (EV100) every light value below is authored against.</summary>
        public const float Exposure = 6.7f;

        public static Light Point(string name, Vector3 position, Color color, float lumen, float range) =>
            Punctual(name, LightType.Point, position, color, lumen, range);

        public static Light Spot(string name, Vector3 position, Quaternion rotation, Color color, float lumen, float range,
            float outerAngle)
        {
            var light = Punctual(name, LightType.Spot, position, color, lumen, range);
            light.transform.rotation = rotation;
            light.spotAngle = outerAngle;
            light.innerSpotAngle = outerAngle * 0.6f;
            return light;
        }

        public static Light Directional(string name, Quaternion rotation, Color color, float lux)
        {
            var light = Create(name, LightType.Directional);
            light.lightUnit = LightUnit.Lux;
            light.intensity = lux;
            light.color = color;
            light.transform.rotation = rotation;
            return light;
        }

        /// <summary>Loads the profile at the path, or creates an empty one.</summary>
        public static VolumeProfile Volume(string profilePath)
        {
            var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(profilePath);
            if (profile != null)
                return profile;

            profile = ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(profile, profilePath);
            return profile;
        }

        public static T Add<T>(VolumeProfile profile) where T : VolumeComponent
        {
            var component = profile.Add<T>();
            component.name = typeof(T).Name;
            AssetDatabase.AddObjectToAsset(component, profile);
            return component;
        }

        private static Light Punctual(string name, LightType type, Vector3 position, Color color, float lumen, float range)
        {
            var light = Create(name, type);
            light.lightUnit = LightUnit.Lumen;
            // Light.intensity is stored in candela; the Inspector shows it back as lumen.
            light.intensity = lumen / (4f * Mathf.PI);
            light.color = color;
            light.range = range;
            light.transform.position = position;
            return light;
        }

        private static Light Create(string name, LightType type)
        {
            var go = new GameObject(name);
            go.AddHDLight(type);
            return go.GetComponent<Light>();
        }
    }
}
