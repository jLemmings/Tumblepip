using System.Collections.Generic;
using Tumblepip.Session;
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
        private static DiceSkin _skin;
        private static readonly Dictionary<(DiceSkin, int), Texture2D> Sides = new Dictionary<(DiceSkin, int), Texture2D>();

        public static Mesh Mesh => _mesh != null ? _mesh : _mesh = BuildMesh();
        public static Texture2D Texture => _texture != null ? _texture : _texture = BuildTexture();

        /// <summary>How dice look from now on.</summary>
        public static DiceSkin Skin
        {
            get => _skin;
            set
            {
                if (_skin == value) return;
                _skin = value;
                if (_texture == null) return;
                Object.Destroy(_texture);
                _texture = null;
                Paint.RefreshDie();
            }
        }

        /// <summary>The colour of a number on the dice.</summary>
        public static Color ColourOf(int number) => DiceLook.Of(_skin).ColourOf(number);

        /// <summary>A flat picture of one side.</summary>
        public static Texture2D SideOf(DiceSkin skin, int number)
        {
            if (Sides.TryGetValue((skin, number), out var side) && side != null) return side;
            const int size = 128;
            side = NewTexture($"Side {number}", size, size);
            var pixels = new Color[size * size];
            Draw(pixels, 0, size, size, DiceLook.Of(skin), number);
            side.SetPixels(pixels);
            side.Apply(true, true);
            return Sides[(skin, number)] = side;
        }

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
            var texture = NewTexture("Die faces", FacePixels * 3, FacePixels * 2);
            var pixels = new Color[texture.width * texture.height];
            for (var face = 0; face < 6; face++)
                Draw(pixels, ((face / 3) * FacePixels * texture.width) + ((face % 3) * FacePixels), texture.width, FacePixels, DiceLook.Of(_skin), face + 1);
            texture.SetPixels(pixels);
            texture.Apply(true, true);
            return texture;
        }

        private static Texture2D NewTexture(string name, int width, int height) => new Texture2D(width, height, TextureFormat.RGBA32, true)
        {
            name = name,
            wrapMode = TextureWrapMode.Clamp,
            filterMode = FilterMode.Trilinear,
            anisoLevel = 4,
        };

        private static void Draw(Color[] pixels, int start, int stride, int size, DiceLook look, int number)
        {
            var grain = new System.Random(number);
            var dots = Dots(number);
            var radius = number == 1 ? 0.17f : 0.105f;
            for (var y = 0; y < size; y++)
            {
                for (var x = 0; x < size; x++)
                {
                    var p = new Vector2((x + 0.5f) / size, (y + 0.5f) / size);
                    var coverage = 0f;
                    foreach (var dot in dots)
                        coverage = Mathf.Max(coverage, Mathf.Clamp01(((radius - Vector2.Distance(p, dot)) * size) + 0.5f));
                    pixels[start + (y * stride) + x] = look.At(number, p, coverage, (float)grain.NextDouble());
                }
            }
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
