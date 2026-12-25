namespace TrackingCamera
{
    using ModApi.Craft;
    using UnityEngine;

    /// <summary>
    /// The radius around the camera's aim point that holds every part of the craft, from the parts'
    /// colliders (exhaust has none). A radius stays about the same when the craft turns.
    /// </summary>
    internal sealed class CraftSize
    {
        // The parts are measured a few per frame, over and over, so a large craft costs no hitch.
        private const int PartsPerFrame = 20;
        private const float EaseSeconds = 0.5f;
        private const float SmallestRadius = 0.5f;

        private ICraftScript _craft;
        private int _next;
        private float _largest;
        private float _measured = SmallestRadius;
        private float _rate;

        /// <summary>The radius in m, eased, so that a lost stage doesn't make the zoom jump.</summary>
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
            _largest = 0f;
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

                var bounds = script.CalculateBounds();

                // A part without colliders has an empty box, which need not be at the part.
                if (bounds.size != Vector3.zero)
                {
                    _largest = Mathf.Max(_largest, (bounds.center - center).magnitude + bounds.extents.magnitude);
                }
            }

            if (_next >= parts.Count)
            {
                _measured = Mathf.Max(_largest, SmallestRadius);
                _next = 0;
                _largest = 0f;
            }
        }
    }
}
