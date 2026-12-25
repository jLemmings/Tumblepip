using UnityEngine;

namespace Tumblepip.View
{
    /// <summary>Pip, the little creature that runs on top of the dice.</summary>
    public sealed class PipView : MonoBehaviour
    {
        private Transform _body;
        private Transform _leftFoot;
        private Transform _rightFoot;
        private Transform _antenna;
        private float _facing = 180;
        private float _blinkIn = 2;
        private Transform[] _eyes;

        public static PipView Create(Transform parent, int playerId, bool isLocal)
        {
            var pip = new GameObject($"Pip {playerId}").AddComponent<PipView>();
            pip.transform.SetParent(parent, false);
            pip.Build(Palette.Player(playerId), isLocal);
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
            _antenna.localRotation = Quaternion.Euler(moving ? -22 : Mathf.Sin(Time.time * 2) * 6, 0, 0);

            _blinkIn -= Time.deltaTime;
            if (_blinkIn < -0.12f) _blinkIn = Random.Range(1.5f, 4f);
            foreach (var eye in _eyes)
                eye.localScale = new Vector3(0.1f, _blinkIn < 0 ? 0.015f : 0.13f, 0.05f);
        }

        private void Build(Color color, bool isLocal)
        {
            var dark = new Color(0.1f, 0.09f, 0.14f);
            _body = Part(PrimitiveType.Sphere, transform, color, Vector3.zero, Vector3.one);
            _leftFoot = Part(PrimitiveType.Sphere, transform, color * 0.7f, Vector3.zero, new Vector3(0.15f, 0.1f, 0.21f));
            _rightFoot = Part(PrimitiveType.Sphere, transform, color * 0.7f, Vector3.zero, new Vector3(0.15f, 0.1f, 0.21f));
            _eyes = new[]
            {
                Part(PrimitiveType.Sphere, transform, dark, new Vector3(-0.09f, 0.39f, 0.185f), Vector3.one),
                Part(PrimitiveType.Sphere, transform, dark, new Vector3(0.09f, 0.39f, 0.185f), Vector3.one),
            };
            _antenna = new GameObject("Antenna").transform;
            _antenna.SetParent(transform, false);
            _antenna.localPosition = new Vector3(0, 0.55f, 0);
            Part(PrimitiveType.Cylinder, _antenna, color * 0.7f, new Vector3(0, 0.08f, 0), new Vector3(0.03f, 0.09f, 0.03f));
            var ball = Part(PrimitiveType.Sphere, _antenna, isLocal ? Color.white : color, new Vector3(0, 0.2f, 0),
                Vector3.one * (isLocal ? 0.14f : 0.1f));
            // Your own Pip glows, so you find it among four.
            if (isLocal) Paint.Glow(ball.GetComponent<Renderer>(), Color.white, Color.white);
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
