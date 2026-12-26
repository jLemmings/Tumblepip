using System;
using System.Collections.Generic;
using Tumblepip.Domain;
using UnityEngine;

namespace Tumblepip.View
{
    /// <summary>
    /// The paper landscape behind everything: sun, clouds, four hills and, on
    /// the start screen, a Pip to play with. It hangs in front of the camera,
    /// and one unit is half the height of the screen.
    /// </summary>
    public sealed class Scenery : MonoBehaviour
    {
        public enum Place
        {
            Home,
            Page,
            Game,
            Icon,
        }

        private const float Distance = 100;

        /// <summary>Wide enough for every phone on its side.</summary>
        private const float HalfWidth = 3;
        private const float PipSize = 0.17f;
        private const float StepSeconds = 0.32f;
        private const float StepWidth = 0.11f;

        /// <summary>How high the sun and the hills are, from 0 to 1 of the screen.</summary>
        private static readonly Dictionary<Place, float[]> Heights = new Dictionary<Place, float[]>
        {
            [Place.Home] = new[] { 0.74f, 0.6f, 0.47f, 0.33f, 0.12f },
            [Place.Page] = new[] { 0.9f, 0.72f, 0.55f, 0.36f, 0.16f },
            [Place.Game] = new[] { 0.93f, 0.81f, 0.31f, 0.33f, 0.24f },
            [Place.Icon] = new[] { 0.68f, 0.46f, 0.34f, 0.2f, 0.07f },
        };

        private static readonly Func<float, float>[] Shapes =
        {
            x => (0.045f * Mathf.Sin((3.4f * x) + 1.9f)) + (0.015f * Mathf.Sin(7.1f * x)),
            x => (0.055f * Mathf.Sin((2.7f * x) + 3.4f)) + (0.018f * Mathf.Sin((6.3f * x) + 1)),
            x => (0.05f * Mathf.Sin((3.7f * x) + 0.6f)) + (0.02f * Mathf.Sin((5.9f * x) + 2)),
            x => (0.045f * Mathf.Sin((3.1f * x) + 4.4f)) + (0.015f * Mathf.Sin(8.3f * x)),
        };

        /// <summary>The hill each tree stands on, where, and its size.</summary>
        private static readonly (int Hill, float X, float Size)[] Trees =
        {
            (1, -0.41f, 0.15f), (1, -0.35f, 0.11f), (2, 0.43f, 0.15f), (3, -0.43f, 0.12f),
            (0, 1.15f, 0.12f), (0, 1.23f, 0.15f), (1, -1.05f, 0.17f), (1, -0.96f, 0.13f), (2, 1.45f, 0.16f), (1, 0.85f, 0.13f),
        };

        private readonly Transform[] _parts = new Transform[5];
        private readonly List<Transform> _clouds = new List<Transform>();
        private Camera _camera;
        private Place _place;
        private Transform _pipPlace;
        private PipView _pip;
        private float _pipX = -0.12f;
        private float _pipFrom = -0.12f;
        private float _step = 1;
        private float _nextStepIn = 1;
        private float _jump;
        private Direction _heading = Direction.South;

        public static Scenery Create(Camera camera, Place place)
        {
            var scenery = new GameObject("Scenery").AddComponent<Scenery>();
            scenery.transform.SetParent(camera.transform, false);
            scenery.transform.localPosition = Vector3.forward * Distance;
            scenery.transform.localScale = Vector3.one * (Distance * Mathf.Tan(camera.fieldOfView * Mathf.Deg2Rad / 2));
            scenery._camera = camera;
            scenery.Build();
            scenery.Show(place);
            scenery.Arrange(1);
            return scenery;
        }

        /// <summary>The paper slides to its new place.</summary>
        public void Show(Place place)
        {
            _place = place;
            _pipPlace.gameObject.SetActive(place == Place.Home);
        }

        /// <summary>Sends Pip along the hill, or up into the air.</summary>
        public void Steer(Direction direction)
        {
            _nextStepIn = 3;
            if (direction == Direction.East || direction == Direction.West) Step(direction);
            else if (_jump <= 0) _jump = 1;
        }

        private void Update()
        {
            Arrange(1 - Mathf.Exp(-6 * Time.unscaledDeltaTime));
            var edge = _camera.aspect + 0.3f;
            foreach (var cloud in _clouds)
            {
                var at = cloud.localPosition;
                at.x += Time.unscaledDeltaTime * 0.02f * cloud.localScale.x;
                if (at.x > edge) at.x = -edge;
                cloud.localPosition = at;
            }
            if (_place == Place.Home) MovePip();
        }

        /// <summary>In landscape, the signs cover the right half of the start screen.</summary>
        private bool IsMenuBeside => _place == Place.Home && _camera.aspect > 1;

        private void Arrange(float share)
        {
            var heights = Heights[_place];
            for (var i = 0; i < _parts.Length; i++)
            {
                var at = _parts[i].localPosition;
                at.y = Mathf.Lerp(at.y, (heights[i] * 2) - 1, share);
                if (i == 0) at.x = _camera.aspect * (_place == Place.Game ? 0.75f : IsMenuBeside ? -0.3f : 0.45f);
                _parts[i].localPosition = at;
            }
        }

        private void Step(Direction direction)
        {
            if (_step < 1) return;
            var aspect = _camera.aspect;
            var right = IsMenuBeside ? -0.35f : aspect - 0.1f;
            var to = Mathf.Clamp(_pipX + (direction.Dx() * StepWidth * PipScale), 0.1f - aspect, right);
            _heading = direction;
            _pipFrom = _pipX;
            _pipX = to;
            _step = 0;
        }

        private float PipScale => IsMenuBeside ? 2 : 1;

        private void MovePip()
        {
            _pipPlace.localScale = Vector3.one * (PipSize * PipScale);
            _nextStepIn -= Time.unscaledDeltaTime;
            if (_nextStepIn <= 0)
            {
                _nextStepIn = UnityEngine.Random.Range(0.6f, 2.2f);
                if (UnityEngine.Random.value < 0.35f) _heading = Direction.South;
                else Step(UnityEngine.Random.value < 0.5f ? Direction.East : Direction.West);
            }
            _step = Mathf.Min(1, _step + (Time.unscaledDeltaTime / StepSeconds));
            _jump = Mathf.Max(0, _jump - (Time.unscaledDeltaTime * 1.6f));
            var x = Mathf.Lerp(_pipFrom, _pipX, _step);
            var hop = (Mathf.Sin(_step * Mathf.PI) * 0.03f * PipScale) + (Mathf.Sin(_jump * Mathf.PI) * 0.2f);
            _pipPlace.localPosition = new Vector3(x, Shapes[0](x) - 0.012f + hop, -0.02f);
            _pip.Show(Vector3.zero, _heading, _step < 1 ? _step : -1);
        }

        private void Build()
        {
            _parts[0] = Group("Sun", transform, 0.4f);
            Shape(_parts[0], Palette.SunGlow, 0.01f, Disc(0, 0, 0.19f));
            Shape(_parts[0], Palette.Sun, 0, Disc(0, 0, 0.14f));
            foreach (var (x, y, size) in new[] { (-0.33f, 0.52f, 1f), (0.2f, 0.62f, 0.75f), (1.3f, 0.7f, 1.2f), (-1.4f, 0.75f, 0.9f) })
                _clouds.Add(BuildCloud(x, y, size));
            for (var i = 0; i < Shapes.Length; i++)
            {
                var hill = _parts[i + 1] = Group($"Hill {i + 1}", transform, 0.3f - (i * 0.07f));
                var behind = i == 0 ? Palette.Background : Palette.Hill(i - 1);
                // The shadow that the edge of the paper throws on what is behind it.
                Shape(hill, Color.Lerp(behind, Palette.Ink, 0.25f), 0.01f, Strip(Shapes[i], 0.014f));
                Shape(hill, Palette.Hill(i), 0, Strip(Shapes[i], 0));
            }
            foreach (var (hill, x, size) in Trees) BuildTree(_parts[hill + 1], x, Shapes[hill](x), size);

            _pipPlace = Group("Pip", _parts[1], 0);
            _pip = PipView.Create(_pipPlace, 0, true);
        }

        private Transform BuildCloud(float x, float y, float size)
        {
            var cloud = Group("Cloud", transform, 0.35f);
            cloud.localPosition += new Vector3(x, y, 0);
            cloud.localScale = Vector3.one * size;
            List<Vector2[]> Puffs(float dx, float dy)
            {
                var puffs = new List<Vector2[]>();
                foreach (var (px, py, r) in new[] { (-0.055f, 0, 0.03f), (-0.015f, 0.022f, 0.042f), (0.035f, 0.01f, 0.034f), (0.07f, -0.006f, 0.024f) })
                    puffs.AddRange(Disc(px + dx, py + dy, r));
                puffs.Add(new[] { new Vector2(dx - 0.055f, dy - 0.03f), new Vector2(dx - 0.055f, dy), new Vector2(dx + 0.07f, dy), new Vector2(dx + 0.07f, dy - 0.03f) });
                return puffs;
            }
            Shape(cloud, Color.Lerp(Palette.Background, Palette.Ink, 0.2f), 0.01f, Puffs(0.008f, -0.012f));
            Shape(cloud, Palette.Sheet, 0, Puffs(0, 0));
            return cloud;
        }

        private static void BuildTree(Transform hill, float x, float y, float size)
        {
            var tree = Group("Tree", hill, -0.01f);
            tree.localPosition += new Vector3(x, y - 0.01f, 0);
            tree.localScale = Vector3.one * size;
            Shape(tree, Palette.Ink, 0.002f, new List<Vector2[]>
            {
                new[] { new Vector2(-0.05f, 0), new Vector2(-0.05f, 0.2f), new Vector2(0.05f, 0.2f), new Vector2(0.05f, 0) },
            });
            Vector2 top = new Vector2(0, 1), left = new Vector2(-0.28f, 0.2f), right = new Vector2(0.28f, 0.2f), middle = new Vector2(0, 0.2f);
            Shape(tree, Palette.Leaf, 0.001f, new List<Vector2[]> { new[] { left, top, middle } });
            Shape(tree, Palette.LeafShade, 0.001f, new List<Vector2[]> { new[] { middle, top, right } });
        }

        private static Transform Group(string name, Transform parent, float depth)
        {
            var group = new GameObject(name).transform;
            group.SetParent(parent, false);
            group.localPosition = new Vector3(0, 0, depth);
            return group;
        }

        private static List<Vector2[]> Disc(float x, float y, float radius)
        {
            var points = new Vector2[40];
            for (var i = 0; i < points.Length; i++)
            {
                // Clockwise, as everything here, so that it faces the camera.
                var angle = -i * 2 * Mathf.PI / points.Length;
                points[i] = new Vector2(x + (Mathf.Cos(angle) * radius), y + (Mathf.Sin(angle) * radius));
            }
            return new List<Vector2[]> { points };
        }

        private static List<Vector2[]> Strip(Func<float, float> top, float higher)
        {
            const int steps = 160;
            var pieces = new List<Vector2[]>();
            for (var i = 0; i < steps; i++)
            {
                var left = Mathf.Lerp(-HalfWidth, HalfWidth, i / (float)steps);
                var right = Mathf.Lerp(-HalfWidth, HalfWidth, (i + 1) / (float)steps);
                pieces.Add(new[]
                {
                    new Vector2(left, -HalfWidth), new Vector2(left, top(left) + higher),
                    new Vector2(right, top(right) + higher), new Vector2(right, -HalfWidth),
                });
            }
            return pieces;
        }

        /// <param name="pieces">Convex outlines, clockwise.</param>
        private static void Shape(Transform parent, Color color, float depth, List<Vector2[]> pieces)
        {
            var vertices = new List<Vector3>();
            var triangles = new List<int>();
            foreach (var piece in pieces)
            {
                var start = vertices.Count;
                foreach (var point in piece) vertices.Add(point);
                for (var i = 2; i < piece.Length; i++) triangles.AddRange(new[] { start, start + i - 1, start + i });
            }
            var mesh = new Mesh { name = "Paper" };
            mesh.SetVertices(vertices);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateBounds();
            var item = new GameObject("Paper");
            item.transform.SetParent(parent, false);
            item.transform.localPosition = new Vector3(0, 0, depth);
            item.AddComponent<MeshFilter>().sharedMesh = mesh;
            var view = item.AddComponent<MeshRenderer>();
            view.sharedMaterial = Paint.Flat;
            view.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            view.receiveShadows = false;
            Paint.Glow(view, color, Color.black);
        }
    }
}
