using System.Collections.Generic;
using System.Globalization;
using UnityEditor;
using UnityEngine;

namespace ProjectNexus.EditorTools
{
    /// <summary>Boxes whose UVs are measured in metres, so surface textures keep one density on every block.</summary>
    public static class MeshForge
    {
        private const string Folder = "Assets/_Project/Art/Environment/Meshes";
        private const float MetresPerTile = 4f;

        public static Mesh Box(Vector3 size)
        {
            var key = string.Format(CultureInfo.InvariantCulture, "M_Box_{0:0.##}x{1:0.##}x{2:0.##}", size.x, size.y, size.z);
            var path = $"{Folder}/{key}.asset";
            var existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (existing != null)
                return existing;

            var vertices = new List<Vector3>();
            var uvs = new List<Vector2>();
            var triangles = new List<int>();
            var half = size * 0.5f;

            void Face(Vector3 normal, Vector3 right, Vector3 up)
            {
                var start = vertices.Count;
                var width = Mathf.Abs(Vector3.Dot(right, size));
                var height = Mathf.Abs(Vector3.Dot(up, size));
                var center = Vector3.Scale(normal, half);
                var r = right * (width * 0.5f);
                var u = up * (height * 0.5f);
                vertices.AddRange(new[] { center - r - u, center - r + u, center + r + u, center + r - u });
                var uv = new Vector2(width, height) / MetresPerTile;
                uvs.AddRange(new[] { Vector2.zero, new Vector2(0f, uv.y), uv, new Vector2(uv.x, 0f) });
                triangles.AddRange(new[] { start, start + 1, start + 2, start, start + 2, start + 3 });
            }

            Face(Vector3.forward, Vector3.left, Vector3.up);
            Face(Vector3.back, Vector3.right, Vector3.up);
            Face(Vector3.right, Vector3.forward, Vector3.up);
            Face(Vector3.left, Vector3.back, Vector3.up);
            Face(Vector3.up, Vector3.right, Vector3.forward);
            Face(Vector3.down, Vector3.right, Vector3.back);

            var mesh = new Mesh { name = key };
            mesh.SetVertices(vertices);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateTangents();
            mesh.RecalculateBounds();
            AssetUtil.EnsureFolder(Folder);
            AssetDatabase.CreateAsset(mesh, path);
            return mesh;
        }
    }
}
