using System.IO;
using UnityEditor;
using UnityEngine;

namespace ProjectNexus.EditorTools
{
    /// <summary>Small helpers shared by the deterministic generators.</summary>
    public static class AssetUtil
    {
        public static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path))
                return;

            var parent = Path.GetDirectoryName(path)?.Replace('\\', '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
        }

        /// <summary>Loads the asset at <paramref name="path"/> or creates it, keeping its GUID across regenerations.</summary>
        public static T LoadOrCreate<T>(string path) where T : ScriptableObject
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset != null)
                return asset;

            EnsureFolder(Path.GetDirectoryName(path)?.Replace('\\', '/'));
            asset = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(asset, path);
            return asset;
        }

        /// <summary>Assigns a private serialized field of a component or asset from an editor generator.</summary>
        public static void Set(Object target, string field, object value)
        {
            var serialized = new SerializedObject(target);
            var property = serialized.FindProperty(field);
            if (property == null)
                throw new System.InvalidOperationException($"{target.GetType().Name} has no serialized field '{field}'.");

            Apply(property, value);
            serialized.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(target);
        }

        private static void Apply(SerializedProperty property, object value)
        {
            switch (value)
            {
                case null: property.objectReferenceValue = null; break;
                case Object reference: property.objectReferenceValue = reference; break;
                case System.Enum e: property.intValue = System.Convert.ToInt32(e); break;
                case int number: property.intValue = number; break;
                case float number: property.floatValue = number; break;
                case bool flag: property.boolValue = flag; break;
                case string text: property.stringValue = text; break;
                case Color color: property.colorValue = color; break;
                case Vector2 vector: property.vector2Value = vector; break;
                case Vector3 vector: property.vector3Value = vector; break;
                case System.Array array:
                    property.arraySize = array.Length;
                    for (var i = 0; i < array.Length; i++)
                        Apply(property.GetArrayElementAtIndex(i), array.GetValue(i));
                    break;
                default:
                    throw new System.NotSupportedException($"Unsupported value type {value.GetType().Name}.");
            }
        }
    }
}
