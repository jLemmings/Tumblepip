using System.Collections.Generic;
using Tumblepip.Session;
using UnityEngine;

namespace Tumblepip.View
{
    /// <summary>Builds the hats that Pip can wear.</summary>
    internal static class Hats
    {
        private const int Sides = 20;

        private static readonly Dictionary<(float, float, float), Mesh> Meshes = new Dictionary<(float, float, float), Mesh>();

        /// <param name="head">Its origin is a bit below the top of the head.</param>
        public static void Build(Hat hat, Transform head)
        {
            switch (hat)
            {
                case Hat.Acorn:
                    Ball(head, Palette.Acorn, new Vector3(0, -0.01f, 0), new Vector3(0.38f, 0.2f, 0.36f));
                    Frustum(head, Palette.Ink, 0.07f, 0.025f, 0.02f, 0.1f);
                    break;
                case Hat.Party:
                    Frustum(head, Palette.Face(5), 0, 0.14f, 0.012f, 0.3f);
                    Frustum(head, Palette.Face(3), 0, 0.147f, 0.135f, 0.035f);
                    Ball(head, Palette.Cheek, new Vector3(0, 0.31f, 0), Vector3.one * 0.09f);
                    break;
                case Hat.Straw:
                    Frustum(head, Palette.Straw, -0.01f, 0.29f, 0.27f, 0.03f);
                    Frustum(head, Palette.Straw, 0.02f, 0.16f, 0.13f, 0.13f);
                    Frustum(head, Palette.Face(1), 0.02f, 0.166f, 0.158f, 0.04f);
                    break;
                case Hat.TopHat:
                    Frustum(head, Palette.Ink, -0.01f, 0.22f, 0.22f, 0.028f);
                    Frustum(head, Palette.Ink, 0.015f, 0.135f, 0.15f, 0.24f);
                    Frustum(head, Palette.Face(1), 0.018f, 0.142f, 0.144f, 0.05f);
                    break;
                case Hat.Crown:
                    Frustum(head, Palette.Gold, -0.01f, 0.15f, 0.165f, 0.1f);
                    for (var i = 0; i < 5; i++)
                    {
                        var around = Quaternion.Euler(0, 180 + (i * 72), 0) * new Vector3(0, 0, 0.135f);
                        Frustum(head, Palette.Gold, 0.08f, 0.045f, 0.003f, 0.11f).localPosition += around;
                        Ball(head, Palette.Face(1), around + new Vector3(0, 0.2f, 0), Vector3.one * 0.045f);
                    }
                    break;
            }
        }

        private static void Ball(Transform parent, Color colour, Vector3 position, Vector3 size)
        {
            var ball = Paint.Primitive(PrimitiveType.Sphere, parent, colour);
            ball.localPosition = position;
            ball.localScale = size;
        }

        /// <summary>A cone whose tip may be cut off.</summary>
        private static Transform Frustum(Transform parent, Color colour, float from, float bottom, float top, float height)
        {
            var part = Paint.Primitive(PrimitiveType.Cylinder, parent, colour);
            part.localPosition = new Vector3(0, from, 0);
            part.GetComponent<MeshFilter>().sharedMesh = MeshOf(bottom, top, height);
            return part;
        }

        private static Mesh MeshOf(float bottom, float top, float height)
        {
            if (Meshes.TryGetValue((bottom, top, height), out var mesh) && mesh != null) return mesh;
            var vertices = new List<Vector3>();
            var triangles = new List<int>();
            Vector3 At(int i, float radius, float y)
            {
                var angle = i * 2 * Mathf.PI / Sides;
                return new Vector3(Mathf.Sin(angle) * radius, y, Mathf.Cos(angle) * radius);
            }
            void Add(params Vector3[] corners)
            {
                var start = vertices.Count;
                vertices.AddRange(corners);
                for (var i = 2; i < corners.Length; i++) triangles.AddRange(new[] { start, start + i - 1, start + i });
            }
            for (var i = 0; i < Sides; i++)
            {
                Add(At(i, bottom, 0), At(i, top, height), At(i + 1, top, height), At(i + 1, bottom, 0));
                Add(new Vector3(0, height, 0), At(i + 1, top, height), At(i, top, height));
                Add(Vector3.zero, At(i, bottom, 0), At(i + 1, bottom, 0));
            }
            // Every triangle has to face away from the middle.
            for (var i = 0; i < triangles.Count; i += 3)
            {
                Vector3 a = vertices[triangles[i]], b = vertices[triangles[i + 1]], c = vertices[triangles[i + 2]];
                var outward = ((a + b + c) / 3) - new Vector3(0, height / 2, 0);
                if (Vector3.Dot(Vector3.Cross(b - a, c - a), outward) < 0)
                    (triangles[i + 1], triangles[i + 2]) = (triangles[i + 2], triangles[i + 1]);
            }
            mesh = new Mesh { name = "Frustum" };
            mesh.SetVertices(vertices);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return Meshes[(bottom, top, height)] = mesh;
        }
    }
}
