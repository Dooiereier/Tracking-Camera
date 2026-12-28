namespace TrackingCamera
{
    using System;
    using UnityEngine;

    /// <summary>
    /// Someone operating the camera by hand: the craft floats slowly around its spot in the picture, and the camera
    /// falls behind a little while the craft speeds up. All of it is slow by design. The drift depends on time
    /// alone, and the craft's speed is smoothed over seconds, because the game moves the craft unevenly from frame
    /// to frame, which would show as shake.
    /// There is more of it the narrower the view and the faster the craft would cross it.
    /// Offsets are shares of the picture's height, x to the right and y up.
    /// </summary>
    internal sealed class OperatedCamera
    {
        /// <summary>How long the operator hesitates when the craft falls apart, in s.</summary>
        public const float Hesitation = 0.5f;

        /// <summary>How slowly the operator then goes to what is left of it. About 3 times this in all, in s.</summary>
        public const float RefocusSeconds = 1.2f;

        /// <summary>The aim never gets further off than this.</summary>
        public const float Limit = 0.2f;

        private const float LongestGap = 0.25f;

        // In a frame longer than this the game moves the craft for only part of the time: no measure of its speed.
        private const float LongestMeasured = 0.07f;
        private const float FadeSeconds = 2f;

        // The drift: a long and a shorter wave each way.
        private const float LongWave = 0.022f;
        private const float LongSeconds = 26f;
        private const float ShortWave = 0.01f;
        private const float ShortSeconds = 16f;
        private const float Upright = 0.7f;

        // Falling behind: the difference between the craft's speed and the same a little later, both smoothed.
        private const float SmoothSeconds = 0.65f;
        private const float BehindSeconds = 0.6f;
        private const float MostBehind = 0.08f;

        // After a cut the speed has to be found first, and the first frames are uneven: no falling behind until then.
        private const float FirstSmoothSeconds = 0.05f;
        private const float SmoothGrowth = 0.25f;
        private const float BehindAfter = 1.5f;
        private const float BehindFully = 4f;

        private const float ZoomSeconds = 1f;

        // Half as much of everything in a view of this many degrees; next to nothing in the widest.
        private const float HalfView = 5f;

        // The drift with the camera at rest, following very fast, and the picture heights per s halfway between those.
        private const float RestShare = 0.25f;
        private const float FastShare = 1.25f;
        private const float HalfSpeed = 0.4f;
        private const float ShareSeconds = 3f;

        private readonly System.Random _random;
        private readonly Vector2[] _speeds = new Vector2[4];
        private readonly float[] _phases = new float[4];
        private readonly float[] _periods = new float[4];

        private bool _known;
        private bool _moving;
        private Vector3d _direction;
        private float _distance;
        private float _height;
        private float _share;
        private float _strength;
        private float _time;

        // For how long the craft's speed has been measured, in s.
        private float _measured;
        private float _zoomShare;
        private float _turnShare;

        // The distance's change that the zoom hasn't followed yet, as a logarithm.
        private float _zoom;

        public OperatedCamera(System.Random random)
        {
            _random = random;
            Settle();
        }

        /// <summary>Where the craft is in the picture.</summary>
        public Vector2 Offset => Vector2.ClampMagnitude(((Drift * _turnShare) + Behind) * (_zoomShare * _share * _strength), Limit);

        /// <summary>The distance the zoom is set for, as a factor on the true one.</summary>
        public float ZoomDistance => Mathf.Exp(-_zoom * _share * _strength);

        private Vector2 Drift =>
            new Vector2(Wave(0, LongWave) + Wave(1, ShortWave), (Wave(2, LongWave) + Wave(3, ShortWave)) * Upright);

        private Vector2 Behind
        {
            get
            {
                var behind = (_speeds[2] - _speeds[3]) * BehindSeconds;
                return behind * (Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(BehindAfter, BehindFully, _measured)) / (1f + (behind.magnitude / MostBehind)));
            }
        }

        /// <summary>A cut: starts with the drift going on, and the camera already turning along.</summary>
        public void Cut()
        {
            _known = false;
            Settle();
        }

        /// <summary>The picture stays as it is, wherever the craft is now: while paused, or for another craft.</summary>
        public void Hold(Vector3d direction, float distance)
        {
            _direction = direction;
            _distance = distance;
            _known = true;
        }

        /// <param name="direction">To the craft. Like the next two a unit vector, in directions that turn with the planet.</param>
        /// <param name="right">To the right in the picture.</param>
        /// <param name="up">Up in the picture.</param>
        /// <param name="height">The picture's height at a distance of 1.</param>
        /// <param name="distance">To the craft, in m.</param>
        /// <param name="seconds">Since the last call.</param>
        /// <param name="strength">1 is normal.</param>
        /// <param name="on">Off fades it out.</param>
        public void Follow(Vector3d direction, Vector3d right, Vector3d up, float height, float distance, float seconds, float strength, bool on)
        {
            var moved = direction - _direction;
            var farther = _distance > 0f ? Mathf.Log(distance / _distance) : 0f;
            var gap = !_known || seconds <= 0f || seconds > LongestGap;
            Hold(direction, distance);
            _strength = strength;
            _share = Mathf.MoveTowards(_share, on ? 1f : 0f, seconds / FadeSeconds);
            if (!on)
            {
                if (_share <= 0f)
                {
                    Settle();
                }

                return;
            }

            if (gap)
            {
                return;
            }

            _time += seconds;
            _zoom = (_zoom + farther) * Mathf.Exp(-seconds / ZoomSeconds);

            if (seconds <= LongestMeasured)
            {
                Measure(new Vector2((float)Vector3d.Dot(moved, right), (float)Vector3d.Dot(moved, up)) / (height * seconds), height, seconds);
            }

            var view = 2f * Mathf.Atan(0.5f * height) * Mathf.Rad2Deg;
            var speed = _speeds[_speeds.Length - 1].magnitude;
            var zoomShare = HalfView / (HalfView + view);
            var turnShare = Mathf.Lerp(RestShare, FastShare, speed / (speed + HalfSpeed));

            // Slowly, or the craft would jump in the picture when the zoom does. After a cut there is nothing to jump from.
            var old = _zoomShare > 0f ? Mathf.Exp(-seconds / Mathf.Min(ShareSeconds, FirstSmoothSeconds + _measured)) : 0f;
            _zoomShare = Mathf.Lerp(zoomShare, _zoomShare, old);
            _turnShare = Mathf.Lerp(turnShare, _turnShare, old);
        }

        private void Measure(Vector2 speed, float height, float seconds)
        {
            // The same turn is a larger share of a narrower picture.
            var narrower = _moving ? _height / height : 0f;
            _height = height;
            _measured += seconds;
            var kept = Mathf.Exp(-seconds / Mathf.Min(SmoothSeconds, FirstSmoothSeconds + (_measured * SmoothGrowth)));
            for (var i = 0; i < _speeds.Length; i++)
            {
                speed = _speeds[i] = _moving ? Vector2.Lerp(speed, _speeds[i] * narrower, kept) : speed;
            }

            _moving = true;
        }

        private void Settle()
        {
            _moving = false;
            _time = 0f;
            _measured = 0f;
            _zoomShare = 0f;
            _turnShare = 0f;
            _zoom = 0f;
            for (var i = 0; i < _speeds.Length; i++)
            {
                _speeds[i] = Vector2.zero;
                _phases[i] = Between(0f, 2f * Mathf.PI);
                _periods[i] = (i % 2 == 0 ? LongSeconds : ShortSeconds) * Between(0.9f, 1.15f);
            }
        }

        private float Wave(int index, float size) =>
            size * Mathf.Sin(_phases[index] + (2f * Mathf.PI * _time / _periods[index]));

        private float Between(float from, float to) => from + ((to - from) * (float)_random.NextDouble());
    }
}
