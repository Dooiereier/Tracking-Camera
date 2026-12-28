namespace TrackingCamera
{
    using System.Collections.Generic;
    using ModApi.Craft;
    using UnityEngine;

    /// <summary>
    /// The radius around the craft's center that holds every part of it, from the parts' own colliders. Parts far
    /// apart from the rest don't count, such as launch pad cameras built as parts of the rocket. The game's CalculateBounds would do that too, but it counts an engine's exhaust as well: a
    /// burning engine has a collider as long as its flame, to damage what it hits. A radius stays about the same when the craft turns.
    /// Not to be measured while the game moves its origin: the colliders are still at their old place then.
    /// </summary>
    internal sealed class CraftSize
    {
        // The parts are measured a few per frame, over and over, so a large craft costs no hitch.
        private const int PartsPerFrame = 20;
        private const float EaseSeconds = 0.5f;
        private const float SmallestRadius = 0.5f;

        private ICraftScript _craft;
        private int _next;

        // Per collider the distance to its near and its far side.
        private readonly List<Vector2> _spans = new List<Vector2>();
        private float _measured = SmallestRadius;
        private float _rate;

        /// <summary>The radius in m, eased, so that a lost stage changes it gradually.</summary>
        public float Radius { get; private set; } = SmallestRadius;

        /// <summary>The whole craft at once, without easing.</summary>
        public void MeasureNow(ICraftScript craft, Vector3 center)
        {
            Restart(craft);
            Measure(center, int.MaxValue);
            Radius = _measured;
            _rate = 0f;
        }

        public void Update(ICraftScript craft, Vector3 center, float seconds)
        {
            if (!ReferenceEquals(craft, _craft))
            {
                Restart(craft);
            }

            Measure(center, PartsPerFrame);
            if (seconds > 0f)
            {
                Radius = Mathf.SmoothDamp(Radius, _measured, ref _rate, EaseSeconds, Mathf.Infinity, seconds);
            }
        }

        private void Restart(ICraftScript craft)
        {
            _craft = craft;
            _next = 0;
            _spans.Clear();
        }

        private void Measure(Vector3 center, int count)
        {
            var parts = _craft.Data.Assembly.Parts;
            for (; count > 0 && _next < parts.Count; count--, _next++)
            {
                var script = parts[_next].PartScript;
                if (script as Object == null || script.Disconnected)
                {
                    continue;
                }

                foreach (var part in script.Colliders)
                {
                    var collider = part != null ? part.Collider : null;
                    if (collider != null && collider.enabled && !collider.isTrigger)
                    {
                        var bounds = collider.bounds;
                        var middle = (bounds.center - center).magnitude;
                        var half = bounds.extents.magnitude;
                        _spans.Add(new Vector2(middle - half, middle + half));
                    }
                }
            }

            if (_next >= parts.Count)
            {
                _measured = Mathf.Max(PlaceGeometry.Reach(_spans), SmallestRadius);
                _next = 0;
                _spans.Clear();
            }
        }
    }
}
