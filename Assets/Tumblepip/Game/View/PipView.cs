using Tumblepip.Session;
using UnityEngine;

namespace Tumblepip.View
{
    /// <summary>Pip, the little creature that runs on top of the dice: a seed with two leaves.</summary>
    public sealed class PipView : MonoBehaviour
    {
        private Transform _body;
        private Transform _leftFoot;
        private Transform _rightFoot;
        private Transform _leaves;
        private float _facing = 180;
        private float _blinkIn = 2;
        private Transform[] _eyes;

        public static PipView Create(Transform parent, int playerId, bool isLocal, Look look = default)
        {
            var pip = new GameObject($"Pip {playerId}").AddComponent<PipView>();
            pip.transform.SetParent(parent, false);
            pip.Build(Palette.Player(playerId), isLocal, look);
            return pip;
        }

        /// <param name="stride">0 to 1 during a step, or negative when standing.</param>
        public void Show(Vector3 feet, Domain.Direction heading, float stride)
        {
            var target = heading switch
            {
                Domain.Direction.North => 0f,
                Domain.Direction.East => 90f,
                Domain.Direction.South => 180f,
                _ => 270f,
            };
            _facing = Mathf.MoveTowardsAngle(_facing, target, Time.deltaTime * 900);
            transform.SetLocalPositionAndRotation(feet, Quaternion.Euler(0, _facing, 0));
            transform.localScale = Vector3.one * 1.25f;

            var moving = stride >= 0;
            var swing = moving ? Mathf.Sin(stride * Mathf.PI * 2) * 0.12f : 0;
            _leftFoot.localPosition = new Vector3(-0.1f, 0.05f + Mathf.Max(0, swing * 0.5f), 0.02f + swing);
            _rightFoot.localPosition = new Vector3(0.1f, 0.05f + Mathf.Max(0, -swing * 0.5f), 0.02f - swing);
            var breath = Mathf.Sin(Time.time * 3) * 0.015f;
            var hop = moving ? Mathf.Sin(stride * Mathf.PI) * 0.05f : 0;
            _body.localPosition = new Vector3(0, 0.33f + hop, 0);
            _body.localScale = new Vector3(0.46f - breath, 0.5f + breath + hop, 0.42f - breath);
            _leaves.localRotation = Quaternion.Euler(moving ? -22 : Mathf.Sin(Time.time * 2) * 6, 0, 0);

            _blinkIn -= Time.deltaTime;
            if (_blinkIn < -0.12f) _blinkIn = Random.Range(1.5f, 4f);
            foreach (var eye in _eyes)
                eye.localScale = new Vector3(0.1f, _blinkIn < 0 ? 0.015f : 0.13f, 0.05f);
        }

        private void Build(Color color, bool isLocal, Look look)
        {
            var dark = Palette.Ink;
            _body = Part(PrimitiveType.Sphere, transform, color, Vector3.zero, Vector3.one);
            _leftFoot = Part(PrimitiveType.Sphere, transform, color * 0.7f, Vector3.zero, new Vector3(0.15f, 0.1f, 0.21f));
            _rightFoot = Part(PrimitiveType.Sphere, transform, color * 0.7f, Vector3.zero, new Vector3(0.15f, 0.1f, 0.21f));
            _eyes = new[]
            {
                Part(PrimitiveType.Sphere, transform, dark, new Vector3(-0.09f, 0.39f, 0.185f), Vector3.one),
                Part(PrimitiveType.Sphere, transform, dark, new Vector3(0.09f, 0.39f, 0.185f), Vector3.one),
            };
            _leaves = new GameObject("Leaves").transform;
            _leaves.SetParent(transform, false);
            _leaves.localPosition = new Vector3(0, 0.55f, 0);
            var hasHat = look.Hat != Hat.None;
            var (light, shade) = Palette.LeavesOf(look.Leaves);
            foreach (var side in new[] { -1, 1 })
            {
                var leaf = Part(PrimitiveType.Sphere, _leaves, side < 0 ? light : shade,
                    hasHat ? new Vector3(side * 0.2f, 0, 0) : new Vector3(side * 0.1f, 0.1f, 0), new Vector3(0.13f, 0.27f, 0.06f));
                leaf.localRotation = Quaternion.Euler(0, 0, side * (hasHat ? -75 : -52));
                Part(PrimitiveType.Sphere, transform, Palette.Cheek, new Vector3(side * 0.15f, 0.3f, 0.155f), new Vector3(0.07f, 0.045f, 0.04f));
            }
            // Your own Pip has a flower, so you find it among four.
            if (isLocal) Part(PrimitiveType.Sphere, _leaves, Palette.Face(3),
                hasHat ? new Vector3(0.13f, 0.03f, 0.13f) : new Vector3(0, 0.09f, 0), Vector3.one * 0.12f);
            Hats.Build(look.Hat, _leaves);
        }

        private static Transform Part(PrimitiveType type, Transform parent, Color color, Vector3 position, Vector3 scale)
        {
            var part = Paint.Primitive(type, parent, color);
            part.localPosition = position;
            part.localScale = scale;
            return part;
        }
    }
}
