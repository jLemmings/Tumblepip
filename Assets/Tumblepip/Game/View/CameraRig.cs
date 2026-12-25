using UnityEngine;

namespace Tumblepip.View
{
    /// <summary>
    /// Looks at the board from the front, so that swiping up always moves up.
    /// Keeps the whole board inside the part of the screen the UI leaves free.
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public sealed class CameraRig : MonoBehaviour
    {
        private const float Pitch = 56;

        private Camera _camera;
        private Rect _target = new Rect(0, 0, 1, 1);
        private Vector2 _board = new Vector2(7, 7);
        private bool _dirty = true;
        private float _aspect;

        public Camera Camera => _camera != null ? _camera : _camera = GetComponent<Camera>();

        /// <param name="viewport">Free area, from 0 to 1 with the origin at the bottom left.</param>
        public void Frame(Rect viewport, Vector2 board)
        {
            if (viewport == _target && board == _board) return;
            _target = viewport;
            _board = board;
            _dirty = true;
        }

        private void LateUpdate()
        {
            if (!_dirty && Mathf.Approximately(_aspect, Camera.aspect)) return;
            if (_target.width < 0.05f || _target.height < 0.05f) return;
            _aspect = Camera.aspect;
            _dirty = false;
            Fit();
        }

        private void Fit()
        {
            var rotation = Quaternion.Euler(Pitch, 0, 0);
            var distance = 16f;
            var focus = Vector3.zero;
            for (var i = 0; i < 12; i++)
            {
                transform.SetPositionAndRotation(focus - (rotation * Vector3.forward * distance), rotation);
                var bounds = Project();
                var scale = Mathf.Max(bounds.width / _target.width, bounds.height / _target.height);
                distance = Mathf.Clamp(distance * scale, 4, 200);
                var off = bounds.center - _target.center;
                var viewHeight = 2 * distance * Mathf.Tan(Camera.fieldOfView * Mathf.Deg2Rad / 2);
                focus += rotation * new Vector3(off.x * viewHeight * Camera.aspect, off.y * viewHeight, 0);
            }
            transform.position = focus - (rotation * Vector3.forward * distance);
        }

        private Rect Project()
        {
            var min = Vector2.positiveInfinity;
            var max = Vector2.negativeInfinity;
            foreach (var x in new[] { -0.5f, 0.5f })
            {
                foreach (var z in new[] { -0.5f, 0.5f })
                {
                    foreach (var y in new[] { -0.4f, 1.5f })
                    {
                        var p = (Vector2)Camera.WorldToViewportPoint(
                            new Vector3(x * (_board.x + 0.3f), y, z * (_board.y + 0.3f)));
                        min = Vector2.Min(min, p);
                        max = Vector2.Max(max, p);
                    }
                }
            }
            return Rect.MinMaxRect(min.x, min.y, max.x, max.y);
        }
    }
}
