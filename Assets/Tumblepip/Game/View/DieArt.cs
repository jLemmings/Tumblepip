using System.Collections.Generic;
using UnityEngine;

namespace Tumblepip.View
{
    /// <summary>Makes the paper die and the texture with its six faces.</summary>
    public static class DieArt
    {
        public const float Half = 0.47f;
        private const float Radius = 0.035f;
        private const int FacePixels = 256;

        // The way round of Orientation.Initial: 1 up, 2 north, 3 east.
        private static readonly Vector3[] Axes =
        {
            Vector3.up, Vector3.forward, Vector3.right, Vector3.left, Vector3.back, Vector3.down,
        };

        private static Mesh _mesh;
        private static Texture2D _texture;

        public static Mesh Mesh => _mesh != null ? _mesh : _mesh = BuildMesh();
        public static Texture2D Texture => _texture != null ? _texture : _texture = BuildTexture();

        /// <summary>The rotation that shows <paramref name="o"/>.</summary>
        public static Quaternion RotationOf(Domain.Orientation o) =>
            Quaternion.Inverse(Quaternion.LookRotation(Axes[o.North - 1], Axes[o.Top - 1]));

        private static Mesh BuildMesh()
        {
            var steps = new List<float>();
            const int corner = 5;
            for (var i = 0; i <= corner; i++) steps.Add(-Half + (Radius * i / corner));
            for (var i = 0; i <= corner; i++) steps.Add(Half - Radius + (Radius * i / corner));

            var vertices = new List<Vector3>();
            var normals = new List<Vector3>();
            var uvs = new List<Vector2>();
            var triangles = new List<int>();
            for (var face = 0; face < 6; face++)
            {
                var n = Axes[face];
                var u = new Vector3(n.y, n.z, n.x);
                var v = Vector3.Cross(n, u);
                var start = vertices.Count;
                foreach (var b in steps)
                {
                    foreach (var a in steps)
                    {
                        var p = (n * Half) + (u * a) + (v * b);
                        const float inner = Half - Radius;
                        var core = new Vector3(Mathf.Clamp(p.x, -inner, inner),
                            Mathf.Clamp(p.y, -inner, inner), Mathf.Clamp(p.z, -inner, inner));
                        var normal = (p - core).normalized;
                        vertices.Add(core + (normal * Radius));
                        normals.Add(normal);
                        uvs.Add(new Vector2(((face % 3) + 0.5f + (a / Half * 0.49f)) / 3f,
                            ((face / 3) + 0.5f + (b / Half * 0.49f)) / 2f));
                    }
                }
                var size = steps.Count;
                for (var row = 0; row < size - 1; row++)
                {
                    for (var column = 0; column < size - 1; column++)
                    {
                        var i = start + (row * size) + column;
                        // Clockwise seen from outside, as v is n x u.
                        triangles.AddRange(new[] { i, i + 1, i + size, i + 1, i + size + 1, i + size });
                    }
                }
            }
            var mesh = new Mesh { name = "Die" };
            mesh.SetVertices(vertices);
            mesh.SetNormals(normals);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateBounds();
            return mesh;
        }

        private static Texture2D BuildTexture()
        {
            var texture = new Texture2D(FacePixels * 3, FacePixels * 2, TextureFormat.RGBA32, true)
            {
                name = "Die faces",
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Trilinear,
                anisoLevel = 4,
            };
            var grain = new System.Random(1);
            var pixels = new Color[texture.width * texture.height];
            for (var face = 0; face < 6; face++)
            {
                var background = Palette.Face(face + 1);
                var dots = Dots(face + 1);
                var radius = face == 0 ? 0.17f : 0.105f;
                for (var y = 0; y < FacePixels; y++)
                {
                    for (var x = 0; x < FacePixels; x++)
                    {
                        var p = new Vector2((x + 0.5f) / FacePixels, (y + 0.5f) / FacePixels);
                        var coverage = 0f;
                        foreach (var dot in dots)
                            coverage = Mathf.Max(coverage, Mathf.Clamp01(((radius - Vector2.Distance(p, dot)) * FacePixels) + 0.5f));
                        // A lighter edge where the paper is folded.
                        var edge = Mathf.Min(Mathf.Min(p.x, 1 - p.x), Mathf.Min(p.y, 1 - p.y));
                        var paper = Color.Lerp(background, Color.white, edge < 0.035f ? 0.45f : (float)grain.NextDouble() * 0.05f);
                        pixels[((((face / 3) * FacePixels) + y) * texture.width) + ((face % 3) * FacePixels) + x] =
                            Color.Lerp(paper, Palette.DiePip, coverage);
                    }
                }
            }
            texture.SetPixels(pixels);
            texture.Apply(true, true);
            return texture;
        }

        /// <summary>Where the dots of a number are, from 0 to 1.</summary>
        public static Vector2[] Dots(int number)
        {
            const float low = 0.26f, mid = 0.5f, high = 0.74f;
            Vector2 a = new Vector2(low, low), b = new Vector2(high, high),
                c = new Vector2(low, high), d = new Vector2(high, low), centre = new Vector2(mid, mid);
            return number switch
            {
                1 => new[] { centre },
                2 => new[] { a, b },
                3 => new[] { a, centre, b },
                4 => new[] { a, b, c, d },
                5 => new[] { a, b, c, d, centre },
                _ => new[] { a, b, c, d, new Vector2(low, mid), new Vector2(high, mid) },
            };
        }
    }
}
