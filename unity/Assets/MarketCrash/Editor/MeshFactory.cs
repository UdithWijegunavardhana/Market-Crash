using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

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

        /// <summary>A flat patch with an uneven rim, lying on the ground.</summary>
        /// <param name="wobble">How far the rim strays, as a share of the radius.</param>
        public static Mesh Blob(string name, float radius, float wobble, int sides, int seed)
        {
            Vector3 Rim(int i)
            {
                var angle = 2f * Mathf.PI * (i % sides) / sides;
                var way = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
                var stray = Stray(way.x * 1.7f, way.z * 1.7f, seed) * 0.7f + Stray(way.x * 6f, way.z * 6f, seed) * 0.3f;
                return way * radius * (1f + wobble * stray);
            }
            var vertices = new List<Vector3>();
            for (var i = 0; i < sides; i++) vertices.AddRange(new[] { Vector3.zero, Rim(i + 1), Rim(i) });
            return SaveMesh(name, vertices);
        }

        /// <summary>A strip along a path, with a ragged edge. It keeps the path's own coordinates, so strips that cross look like one.</summary>
        public static Mesh Strip(string name, IReadOnlyList<Vector3> path, float width, float wobble, int seed)
        {
            Vector3 Edge(int i, float side)
            {
                var ahead = path[Mathf.Min(i + 1, path.Count - 1)] - path[Mathf.Max(i - 1, 0)];
                var across = new Vector3(ahead.z, 0f, -ahead.x).normalized;
                return path[i] + across * side * (width / 2f + Stray(i * 0.4f, side * 9f, seed) * wobble);
            }
            var vertices = new List<Vector3>();
            for (var i = 0; i < path.Count - 1; i++)
                vertices.AddRange(new[] { Edge(i, -1f), Edge(i + 1, -1f), Edge(i + 1, 1f), Edge(i, -1f), Edge(i + 1, 1f), Edge(i, 1f) });
            return SaveMesh(name, vertices);
        }

        /// <summary>Loose triangles, three corners each.</summary>
        public static Mesh Triangles(string name, List<Vector3> corners) => SaveMesh(name, corners);

        /// <summary>A pointed leaf along z, folded along the middle. The foliage shader shows both sides.</summary>
        /// <param name="droop">How far the tip hangs below a straight leaf.</param>
        public static Mesh LeafShape(string name, float length, float width, float droop)
        {
            const float fold = 0.22f;
            var spans = new[] { (at: 0f, wide: 0.12f), (at: 0.35f, wide: 1f), (at: 0.7f, wide: 0.7f), (at: 1f, wide: 0f) };
            Vector3 At(int i, float side)
            {
                var (at, wide) = spans[i];
                var half = wide * width / 2f;
                return new Vector3(side * half, Mathf.Abs(side) * half * fold - droop * at * at, at * length);
            }
            var vertices = new List<Vector3>();
            for (var i = 0; i < spans.Length - 1; i++)
            foreach (var side in new[] { -1f, 1f })
            {
                var quad = new[] { At(i, 0f), At(i + 1, 0f), At(i + 1, side), At(i, 0f), At(i + 1, side), At(i, side) };
                vertices.AddRange(side > 0f ? quad : quad.Reverse());
            }
            return SaveMesh(name, vertices);
        }

        /// <summary>A squat ball with ribs, such as a pumpkin, standing on the ground.</summary>
        public static Mesh Ribbed(string name, float radius, float height, int ribs)
        {
            const int perRib = 3;
            const int rings = 6;
            Vector3 At(int ring, int step)
            {
                var up = Mathf.PI * ring / rings;
                var dent = step % perRib == 0 ? 0.86f : 1f;
                var angle = 2f * Mathf.PI * step / (ribs * perRib);
                var reach = Mathf.Pow(Mathf.Clamp01(Mathf.Sin(up)), 0.75f) * radius * dent;
                return new Vector3(Mathf.Cos(angle) * reach, height * (0.5f - Mathf.Cos(up) * 0.5f * (ring == rings ? 0.86f : 1f)), Mathf.Sin(angle) * reach);
            }
            var vertices = new List<Vector3>();
            for (var ring = 0; ring < rings; ring++)
            for (var step = 0; step < ribs * perRib; step++)
                vertices.AddRange(new[] { At(ring, step), At(ring + 1, step), At(ring + 1, step + 1), At(ring, step), At(ring + 1, step + 1), At(ring, step + 1) });
            return SaveMesh(name, vertices);
        }

        /// <summary>Tilled soil: ridges along z that fall away to the ground at an uneven rim.</summary>
        public static Mesh SoilBed(string name, float size, int ridges, float ridgeHeight, int seed)
        {
            const int columns = 30;
            const int rows = 12;
            var vertices = new List<Vector3>();
            var triangles = new List<int>();
            for (var z = 0; z <= rows; z++)
            for (var x = 0; x <= columns; x++)
            {
                var across = (float)x / columns * 2f - 1f;
                var along = (float)z / rows * 2f - 1f;
                var stray = Stray(across * 2.2f, along * 2.2f, seed) * 0.07f;
                var rim = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.8f, 1f, Mathf.Pow(Mathf.Pow(Mathf.Abs(across), 5f) + Mathf.Pow(Mathf.Abs(along), 5f), 0.2f) + stray));
                rim *= 1f - Mathf.InverseLerp(0.9f, 1f, Mathf.Max(Mathf.Abs(across), Mathf.Abs(along)));
                var ridge = 0.5f - 0.5f * Mathf.Cos((across / 0.92f + 1f) * Mathf.PI * ridges);
                var clods = Stray(across * 9f, along * 9f, seed) * 0.022f;
                vertices.Add(new Vector3(across * size / 2f, rim * (0.035f + ridge * ridgeHeight + clods) - 0.02f, along * size / 2f));
                if (x == columns || z == rows) continue;
                var i = z * (columns + 1) + x;
                triangles.AddRange(new[] { i, i + columns + 1, i + 1, i + 1, i + columns + 1, i + columns + 2 });
            }
            var mesh = new Mesh { name = name };
            mesh.SetVertices(vertices);
            mesh.SetTriangles(triangles, 0);
            mesh.SetUVs(0, vertices.ConvertAll(v => new Vector2(v.x + seed * 0.37f, v.z) / 3f));
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return Save(mesh, name + ".asset");
        }

        /// <summary>Joins all parts into one object with one mesh, and removes the parts.</summary>
        public static GameObject Merge(string name, GameObject parts)
        {
            var groups = parts.GetComponentsInChildren<MeshRenderer>().GroupBy(part => part.sharedMaterial).ToList();
            var layers = groups.Select(group =>
            {
                var layer = new Mesh();
                layer.CombineMeshes(group.Select(part => new CombineInstance { mesh = part.GetComponent<MeshFilter>().sharedMesh, transform = part.transform.localToWorldMatrix }).ToArray());
                return new CombineInstance { mesh = layer, transform = Matrix4x4.identity };
            }).ToArray();
            var mesh = new Mesh { name = name };
            mesh.CombineMeshes(layers, false);
            foreach (var layer in layers) UnityEngine.Object.DestroyImmediate(layer.mesh);

            var merged = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
            merged.GetComponent<MeshFilter>().sharedMesh = Save(mesh, name + ".asset");
            merged.GetComponent<MeshRenderer>().sharedMaterials = groups.Select(group => group.Key).ToArray();
            UnityEngine.Object.DestroyImmediate(parts);
            return merged;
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

        public static Material Paint(string name, Color color, float smoothness = 0.08f, Texture2D texture = null) =>
            Coat(name, "Universal Render Pipeline/Lit", color, smoothness, texture);

        /// <summary>A material that another builder has made.</summary>
        public static Material Known(string name) => AssetDatabase.LoadAssetAtPath<Material>(Folder + name + ".mat") ?? throw new FileNotFoundException(name);

        /// <summary>For leaves and grass, which sway in the wind.</summary>
        public static Material Leaf(string name, Color color)
        {
            var leaf = Coat(name, "Market Crash/Foliage", color, 0f, null);
            leaf.SetFloat("_Cutoff", 0f);
            leaf.SetColor("_EmissionColor", Color.clear);
            return leaf;
        }

        /// <summary>Shines by itself. Colors above 1 bloom.</summary>
        public static Material Glow(string name, Color color) => Coat(name, "Universal Render Pipeline/Unlit", color, 0f, null);

        /// <summary>For water drops, smoke and other particles. It takes the color of each particle.</summary>
        public static Material SeeThrough(string name, Color color)
        {
            var material = new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit")) { renderQueue = (int)RenderQueue.Transparent };
            material.SetColor("_BaseColor", color);
            material.SetFloat("_Surface", 1f);
            material.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            material.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            material.SetFloat("_ZWrite", 0f);
            material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            material.SetOverrideTag("RenderType", "Transparent");
            return Save(material, name + ".mat");
        }

        private static Material Coat(string name, string shaderName, Color color, float smoothness, Texture2D texture)
        {
            var shader = Shader.Find(shaderName);
            var path = Folder + name + ".mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                Directory.CreateDirectory(Folder);
                material = new Material(shader);
                AssetDatabase.CreateAsset(material, path);
            }
            material.shader = shader;
            material.SetColor("_BaseColor", color);
            if (material.HasProperty("_Smoothness")) material.SetFloat("_Smoothness", smoothness);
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

        /// <summary>Smooth noise from about -1 to 1.</summary>
        private static float Stray(float x, float y, int seed) => Mathf.PerlinNoise(x + 100f + seed * 7.3f, y + 100f + seed * 3.1f) * 2f - 1f;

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
