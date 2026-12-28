namespace TrackingCamera
{
    using UnityEngine;

    /// <summary>
    /// What a held focus arrow does. First it moves the aim steadily along the craft, in m. Held longer, it moves the
    /// craft over the picture instead, faster and faster. That part is a share of the picture's height, x to the
    /// right and y up, so the craft stays in its corner when it turns or the zoom changes.
    /// </summary>
    internal sealed class Composition
    {
        /// <summary>How long an arrow is held before it speeds up, in s.</summary>
        public const float FasterAfter = 2f;

        /// <summary>The craft's aim point stays this far within the picture's height and width.</summary>
        public const float Reach = 0.45f;

        // A press shorter than this is a single step.
        private const float HoldAfter = 0.25f;

        // Per second: at first 0.5 m every 0.1 s, in the end half a picture's height.
        private const float SlowMetres = 5f;
        private const float FastPictures = 0.5f;
        private const float SpeedUpSeconds = 1.5f;
        private const float SmoothSeconds = 0.25f;
        private const float Arrived = 1e-5f;

        private Vector2 _wanted;
        private Vector2 _speed;
        private float _seconds;

        /// <summary>The arrow that is held now: where the aim goes in the picture. Zero if none.</summary>
        public Vector2 Held { get; set; }

        /// <summary>Where the craft's aim point is in the picture.</summary>
        public Vector2 Offset { get; private set; }

        public bool IsMoved => _wanted != Vector2.zero;

        public void Center() => _wanted = Vector2.zero;

        /// <param name="seconds">Since the last call.</param>
        /// <param name="pictureMetres">The picture's height at the craft, in m.</param>
        /// <param name="aspect">The picture's width as a share of its height.</param>
        /// <returns>How far to move the aim along the craft, in m.</returns>
        public Vector2 Update(float seconds, float pictureMetres, float aspect)
        {
            var metres = Vector2.zero;
            _seconds = Held == Vector2.zero ? 0f : _seconds + seconds;
            if (_seconds > FasterAfter)
            {
                var slow = SlowMetres / pictureMetres;
                var fast = Mathf.Max(FastPictures, slow);
                var speed = slow * Mathf.Pow(fast / slow, Mathf.SmoothStep(0f, 1f, (_seconds - FasterAfter) / SpeedUpSeconds));

                // The aim goes one way, so the craft goes the other way in the picture.
                _wanted -= Held * (speed * seconds);
                _wanted.x = Mathf.Clamp(_wanted.x, -Reach * aspect, Reach * aspect);
                _wanted.y = Mathf.Clamp(_wanted.y, -Reach, Reach);
            }
            else if (_seconds > HoldAfter)
            {
                metres = Held * (SlowMetres * seconds);
            }

            if (seconds > 0f)
            {
                Offset = Vector2.SmoothDamp(Offset, _wanted, ref _speed, SmoothSeconds, Mathf.Infinity, seconds);
                if ((Offset - _wanted).magnitude < Arrived)
                {
                    Offset = _wanted;
                }
            }

            return metres;
        }
    }
}
