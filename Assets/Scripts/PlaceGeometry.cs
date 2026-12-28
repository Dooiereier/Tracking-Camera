namespace TrackingCamera
{
    using System;
    using System.Collections.Generic;
    using UnityEngine;

    /// <summary>
    /// Directions and distances on a round planet, in coordinates that turn with it. "Up" is always a
    /// unit vector from the planet's centre.
    /// </summary>
    internal static class PlaceGeometry
    {
        private const double Radians = Math.PI / 180;

        /// <summary>The level direction for a compass bearing: 0 is north, 90 east, as the game's own flight data has them.</summary>
        public static Vector3d Heading(Vector3d up, double degrees)
        {
            var east = Vector3d.Cross(up, Vector3d.up);

            // At a pole every direction is south or north: take any level one.
            east = east.magnitude > 1e-6 ? east.normalized : Vector3d.Cross(up, new Vector3d(1, 0, 0)).normalized;
            var north = Vector3d.Cross(east, up);
            return north * Math.Cos(degrees * Radians) + east * Math.Sin(degrees * Radians);
        }

        /// <summary>The part of a direction that is level with the ground, not made a unit vector.</summary>
        public static Vector3d Level(Vector3d direction, Vector3d up) => direction - up * Vector3d.Dot(direction, up);

        /// <summary>A level direction turned clockwise as seen from above: 90 degrees is to the right.</summary>
        public static Vector3d Turn(Vector3d up, Vector3d forward, double degrees) =>
            forward * Math.Cos(degrees * Radians) + Vector3d.Cross(up, forward) * Math.Sin(degrees * Radians);

        /// <summary>The point, as an "up", reached by going a distance along the ground in a level direction.</summary>
        public static Vector3d Go(Vector3d up, Vector3d way, double distance, double radius) =>
            up * Math.Cos(distance / radius) + way * Math.Sin(distance / radius);

        /// <summary>
        /// The angle of a picture that turns only partly (a share between 0 and 1 of the angle), from the last
        /// one: counted on past 180 degrees, because a jump by a full turn would show then.
        /// </summary>
        public static float KeepTurning(float last, float angle, float share) =>
            share > 0f && share < 1f ? last + Mathf.DeltaAngle(last, angle) : angle;

        /// <summary>
        /// The zoom after holding the lever: 1 is fully up (closer), -1 fully down (wider). It changes by a
        /// factor per second, so it feels the same at every zoom, and slowly near the middle.
        /// </summary>
        public static float Zoom(float zoom, float lever, float seconds, float doublingsPerSecond) =>
            (float)(zoom * Math.Pow(2, lever * Math.Abs(lever) * doublingsPerSecond * seconds));

        /// <summary>
        /// How far a craft reaches from its center, without what stands far apart from it: going outward it ends
        /// at the first empty stretch of more than half the way so far and 10 m. Sorts the list.
        /// </summary>
        /// <param name="spans">Per piece the distance to its near and its far side.</param>
        public static float Reach(List<Vector2> spans)
        {
            spans.Sort((a, b) => a.x.CompareTo(b.x));
            var reach = 0f;
            foreach (var span in spans)
            {
                if (reach > 0f && span.x > (reach * 1.5f) + 10f)
                {
                    break;
                }

                reach = Mathf.Max(reach, span.y);
            }

            return reach;
        }
    }
}
