using ProjectNexus.Combat;
using ProjectNexus.Core;
using UnityEditor;
using UnityEngine;

namespace ProjectNexus.EditorTools
{
    /// <summary>Primitive-building helpers for placeholder models.</summary>
    public static class Shapes
    {
        /// <summary>A renderer-only primitive: gameplay colliders are added separately.</summary>
        public static GameObject Part(Transform parent, string name, PrimitiveType type, Vector3 position, Vector3 scale,
            Material material, Vector3 euler = default, int layer = GameLayers.Default)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.layer = layer;
            Object.DestroyImmediate(go.GetComponent<Collider>());
            go.transform.SetParent(parent, false);
            go.transform.localPosition = position;
            go.transform.localScale = scale;
            go.transform.localRotation = Quaternion.Euler(euler);
            go.GetComponent<MeshRenderer>().sharedMaterial = material;
            return go;
        }

        public static Transform Node(Transform parent, string name, Vector3 position, int layer = GameLayers.Default)
        {
            var go = new GameObject(name) { layer = layer };
            go.transform.SetParent(parent, false);
            go.transform.localPosition = position;
            return go.transform;
        }

        public static BoxCollider BoxHitbox(Transform parent, string name, Vector3 center, Vector3 size, bool weakPoint)
        {
            var node = Node(parent, name, center, GameLayers.Enemy);
            var box = node.gameObject.AddComponent<BoxCollider>();
            box.size = size;
            AssetUtil.Set(node.gameObject.AddComponent<Hitbox>(), "_weakPoint", weakPoint);
            return box;
        }

        public static SphereCollider SphereHitbox(Transform parent, string name, Vector3 center, float radius, bool weakPoint)
        {
            var node = Node(parent, name, center, GameLayers.Enemy);
            var sphere = node.gameObject.AddComponent<SphereCollider>();
            sphere.radius = radius;
            AssetUtil.Set(node.gameObject.AddComponent<Hitbox>(), "_weakPoint", weakPoint);
            return sphere;
        }

        public static GameObject SavePrefab(GameObject instance, string path)
        {
            AssetUtil.EnsureFolder(System.IO.Path.GetDirectoryName(path)?.Replace('\\', '/'));
            var prefab = PrefabUtility.SaveAsPrefabAsset(instance, path);
            Object.DestroyImmediate(instance);
            return prefab;
        }
    }
}
