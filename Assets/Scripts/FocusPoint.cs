namespace TrackingCamera
{
    using ModApi.Craft;
    using ModApi.Craft.Parts;
    using UnityEngine;

    /// <summary>
    /// The point of the craft that the camera aims at: its center, or a point the player moved it to. A moved
    /// point is kept relative to the command pod, so it stays at the same spot of the craft when the craft
    /// turns, burns fuel or drops a stage. Whenever the point jumps, as at staging, the aim glides after it.
    /// </summary>
    internal sealed class FocusPoint
    {
        private const float StepSeconds = 0.25f;
        public const float NormalRefocusSeconds = 0.8f;

        // In m per frame. Burning fuel moves the center far less than this, a lost stage far more.
        private const float Jump = 0.1f;

        // In m. To a craft further away the camera cuts.
        private const float LongestGlide = 1000f;

        private IPartScript _part;

        // All in the pod's own directions, in m, the first two from the pod.
        private Vector3 _center;
        private Vector3 _moved;
        private Vector3 _glide;
        private Vector3 _speed;
        private float _seconds = NormalRefocusSeconds;
        private float _wait;

        /// <summary>Whether the player moved it away from the craft's center.</summary>
        public bool IsMoved { get; private set; }

        /// <summary>How long the aim stays where it was before it glides after a jump, in s.</summary>
        public float Hesitation { get; set; }

        /// <summary>How slowly it glides after a jump. About 3 times this in all, in s.</summary>
        public float RefocusSeconds { get; set; } = NormalRefocusSeconds;

        /// <summary>The part the focus is kept to. Unlike the craft's center it doesn't jump at staging.</summary>
        public IPartScript Part => _part;

        private Vector3 Goal => IsMoved ? _moved : _center;

        /// <summary>Moves it by a step in the game's present frame.</summary>
        public void Move(Vector3 step)
        {
            if (_part as Object != null)
            {
                var old = Goal;
                _moved = old + (Quaternion.Inverse(_part.Transform.rotation) * step);
                IsMoved = true;
                _wait = 0f;
                GlideFrom(old, StepSeconds);
            }
        }

        /// <summary>Back to the craft's center.</summary>
        public void Center()
        {
            var old = Goal;
            IsMoved = false;
            GlideFrom(old, RefocusSeconds);
        }

        /// <summary>Ends a glide at once, for a cut to another place.</summary>
        public void Settle()
        {
            _part = IsMoved ? _part : null;
            _glide = Vector3.zero;
            _speed = Vector3.zero;
            _wait = 0f;
        }

        /// <summary>Where to aim now. With 0 seconds it doesn't glide on.</summary>
        public Vector3 Follow(ICraftScript craft, Vector3 center, float seconds)
        {
            var part = craft.ActiveCommandPod?.Part?.PartScript ?? craft.RootPart;
            if (part as Object == null)
            {
                return center;
            }

            if (!ReferenceEquals(part, _part))
            {
                Attach(part, craft, center);
            }

            var old = _center;
            _center = ToPart(center);
            if (!IsMoved && (_center - old).magnitude > Jump)
            {
                // The game may move the center in many small jumps: wait only at the first.
                if (_glide.magnitude < Jump)
                {
                    _wait = Hesitation;
                }

                GlideFrom(old, RefocusSeconds);
            }

            _wait -= seconds;
            if (seconds > 0f && _wait <= 0f)
            {
                _glide = Vector3.SmoothDamp(_glide, Vector3.zero, ref _speed, _seconds, Mathf.Infinity, seconds);
            }

            return FromPart(Goal + _glide);
        }

        /// <summary>The goal has just changed: what is still to go grows by that, so the aim itself doesn't jump.</summary>
        private void GlideFrom(Vector3 oldGoal, float seconds)
        {
            _glide += oldGoal - Goal;
            _seconds = seconds;
        }

        /// <summary>Another pod, or another craft: the aim goes on from where it is, unless that is far away.</summary>
        private void Attach(IPartScript part, ICraftScript craft, Vector3 center)
        {
            var known = _part as Object != null;
            var aim = known ? FromPart(Goal + _glide) : center;
            var moved = known ? FromPart(_moved) : center;
            var speed = known ? _part.Transform.rotation * _speed : Vector3.zero;
            IsMoved &= known && ReferenceEquals(_part.CraftScript, craft);
            if ((aim - center).magnitude > LongestGlide)
            {
                aim = IsMoved ? moved : center;
                speed = Vector3.zero;
            }

            _part = part;
            _center = ToPart(center);
            _moved = ToPart(moved);
            _glide = ToPart(aim) - Goal;
            _speed = Quaternion.Inverse(part.Transform.rotation) * speed;
            _seconds = RefocusSeconds;
            _wait = _glide.magnitude < Jump ? 0f : Hesitation;
        }

        private Vector3 ToPart(Vector3 position) => Quaternion.Inverse(_part.Transform.rotation) * (position - _part.Transform.position);

        private Vector3 FromPart(Vector3 point) => _part.Transform.position + (_part.Transform.rotation * point);
    }
}
