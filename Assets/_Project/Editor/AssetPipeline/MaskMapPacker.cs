using UnityEngine;

namespace ProjectNexus.EditorTools
{
    /// <summary>Builds HDRP mask maps: R metallic, G occlusion, B detail mask, A smoothness.</summary>
    public static class MaskMapPacker
    {
        public static Color32[] Pack(Color32[] metallic, Color32[] ao, Color32[] detail, Color32[] roughness, int length)
        {
            var result = new Color32[length];
            for (var i = 0; i < length; i++)
            {
                result[i] = new Color32(
                    Red(metallic, i, 0),
                    Red(ao, i, 255),
                    Red(detail, i, 0),
                    (byte)(255 - Red(roughness, i, 128)));
            }

            return result;
        }

        private static byte Red(Color32[] map, int index, byte fallback) => map == null ? fallback : map[index].r;
    }
}
