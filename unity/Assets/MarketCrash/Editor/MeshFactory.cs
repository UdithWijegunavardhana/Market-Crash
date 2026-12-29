using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace MarketCrash.EditorTools
{
    /// <summary>Makes and saves the few meshes, textures and materials that do not come from a model pack.</summary>
    public static class MeshFactory
    {
        public const string Folder = "Assets/MarketCrash/Art/Generated/";
        private const int TextureSize = 512;

        /// <summary>Spins a profile (x = radius, y = height) around the vertical axis, with flat faces.</summary>
        public static Mesh Lathe(string name, int segments, params Vector2[] profile)
        {
            var vertices = new List<Vector3>();
            for (var i = 0; i < profile.Length - 1; i++)
            for (var s = 0; s < segments; s++)
            {
                var a = Spin(profile[i], s, segments);
                var b = Spin(profile[i + 1], s, segments);
                var c = Spin(profile[i + 1], s + 1, segments);
                var d = Spin(profile[i], s + 1, segments);
                vertices.AddRange(new[] { a, b, c, a, c, d });
            }
            return SaveMesh(name, vertices);
        }

        /// <summary>A solid with this front, reaching the same way forward and back. The outline must be convex and counterclockwise.</summary>
        public static Mesh Extrude(string name, float depth, params Vector2[] outline)
        {
            var vertices = new List<Vector3>();
            Vector3 At(int i, float side) => new Vector3(outline[i % outline.Length].x, outline[i % outline.Length].y, side * depth / 2f);
            for (var i = 0; i < outline.Length; i++)
            {
                if (i > 0 && i < outline.Length - 1) vertices.AddRange(new[] { At(0, 1f), At(i, 1f), At(i + 1, 1f), At(0, -1f), At(i + 1, -1f), At(i, -1f) });
                vertices.AddRange(new[] { At(i, 1f), At(i, -1f), At(i + 1, -1f), At(i, 1f), At(i + 1, -1f), At(i + 1, 1f) });
            }
            return SaveMesh(name, vertices);
        }

        /// <summary>Flat ground around the village that rises into soft hills further out.</summary>
        public static Mesh Ground(float size, int cells, float flatRadius, float hillHeight)
        {
            var step = size / cells;
            var vertices = new List<Vector3>();
            var triangles = new List<int>();
            for (var z = 0; z <= cells; z++)
            for (var x = 0; x <= cells; x++)
            {
                var point = new Vector3(x * step - size / 2f, 0f, z * step - size / 2f);
                var rise = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(flatRadius, size * 0.42f, point.magnitude));
                point.y = rise * hillHeight * Mathf.PerlinNoise(point.x * 0.045f + 50f, point.z * 0.045f + 50f);
                vertices.Add(point);
                if (x == cells || z == cells) continue;
                var i = z * (cells + 1) + x;
                triangles.AddRange(new[] { i, i + cells + 1, i + 1, i + 1, i + cells + 1, i + cells + 2 });
            }
            var mesh = new Mesh { name = "Ground", indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
            mesh.SetVertices(vertices);
            mesh.SetTriangles(triangles, 0);
            mesh.SetUVs(0, vertices.ConvertAll(v => new Vector2(v.x, v.z) / 24f));
            mesh.RecalculateNormals();
            mesh.RecalculateTangents();
            return Save(mesh, "Ground.asset");
        }

        /// <summary>Mottled, tileable color so large surfaces do not look like flat paint.</summary>
        public static Texture2D Mottled(string name, Color low, Color high, float grain)
        {
            var texture = new Texture2D(TextureSize, TextureSize);
            for (var y = 0; y < TextureSize; y++)
            for (var x = 0; x < TextureSize; x++)
            {
                var u = (float)x / TextureSize;
                var v = (float)y / TextureSize;
                var value = 0.5f * Tileable(u, v, 5f) + 0.3f * Tileable(u, v, 19f) + 0.2f * Tileable(u, v, 71f);
                value = Mathf.Clamp01((value - 0.5f) * grain + 0.5f);
                texture.SetPixel(x, y, Color.Lerp(low, high, value));
            }
            var path = Folder + name + ".png";
            Directory.CreateDirectory(Folder);
            File.WriteAllBytes(path, texture.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(texture);
            AssetDatabase.ImportAsset(path);
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        public static Material Paint(string name, Color color, float smoothness = 0.08f, Texture2D texture = null)
        {
            var path = Folder + name + ".mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                Directory.CreateDirectory(Folder);
                material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(material, path);
            }
            material.SetColor("_BaseColor", color);
            material.SetFloat("_Smoothness", smoothness);
            material.SetTexture("_BaseMap", texture);
            material.enableInstancing = true;
            EditorUtility.SetDirty(material);
            return material;
        }

        /// <summary>Saves an asset, replacing the contents of an earlier one so references to it stay valid.</summary>
        public static T Save<T>(T asset, string fileName) where T : UnityEngine.Object
        {
            Directory.CreateDirectory(Folder);
            var path = Folder + fileName;
            var existing = AssetDatabase.LoadAssetAtPath<T>(path);
            if (existing == null)
            {
                AssetDatabase.CreateAsset(asset, path);
                return asset;
            }
            var assetName = existing.name;
            EditorUtility.CopySerialized(asset, existing);
            existing.name = assetName;
            EditorUtility.SetDirty(existing);
            return existing;
        }

        private static float Tileable(float u, float v, float scale)
        {
            float Noise(float x, float y) => Mathf.PerlinNoise(x * scale + 100f, y * scale + 100f);
            return Mathf.Lerp(Mathf.Lerp(Noise(u, v), Noise(u - 1f, v), u), Mathf.Lerp(Noise(u, v - 1f), Noise(u - 1f, v - 1f), u), v);
        }

        private static Vector3 Spin(Vector2 point, int segment, int segments)
        {
            var angle = 2f * Mathf.PI * segment / segments;
            return new Vector3(Mathf.Cos(angle) * point.x, point.y, Mathf.Sin(angle) * point.x);
        }

        private static Mesh SaveMesh(string name, List<Vector3> vertices)
        {
            var triangles = new int[vertices.Count];
            for (var i = 0; i < triangles.Length; i++) triangles[i] = i;
            var mesh = new Mesh { name = name };
            mesh.SetVertices(vertices);
            mesh.SetTriangles(triangles, 0);
            mesh.SetUVs(0, vertices.ConvertAll(v => new Vector2(v.x, v.z) / 4f));
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return Save(mesh, name + ".asset");
        }
    }
}
