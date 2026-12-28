namespace TrackingCamera
{
    using System;

    /// <summary>
    /// The shapes of the mod's icons: how solid each point is, for points from -1 to 1 with y up.
    /// Drawn by code, so the mod needs no image files.
    /// </summary>
    internal static class IconArt
    {
        private const double Edge = 0.03;

        /// <summary>A launch tracking camera: a long lens looking up from a mount on a pedestal.</summary>
        public static double TrackingCamera(double x, double y)
        {
            // The lens, along its own axis: u towards the sky, v across.
            const double tilt = 35.0 * Math.PI / 180.0;
            const double pivotX = -0.08;
            const double pivotY = 0.16;
            var u = ((x - pivotX) * Math.Cos(tilt)) + ((y - pivotY) * Math.Sin(tilt));
            var v = ((y - pivotY) * Math.Cos(tilt)) - ((x - pivotX) * Math.Sin(tilt));
            var body = Box(u, v, -0.62, 0.42, 0.25);
            var hood = Box(u, v, 0.5, 0.88, 0.36);
            var eyepiece = Box(u, v, -0.84, -0.5, 0.13);
            var lens = Math.Max(Math.Max(body, hood), eyepiece);

            // The mount, kept clear of the lens by a gap, with the pivot showing on the lens.
            var arm = Box(y, x - pivotX, -0.5, pivotY, 0.13);
            var foot = Math.Min(Math.Min(y + 0.9, -0.42 - y), 0.3 - (0.35 * (y + 0.42)) - Math.Abs(x - pivotX));
            var mount = Math.Min(Math.Max(arm, foot), -lens - 0.07);
            var pivot = Math.Sqrt((u * u) + (v * v));
            return Math.Max(Solid(lens) * Solid(pivot - 0.11), Solid(mount));
        }

        /// <summary>An arrow, turned clockwise from straight up.</summary>
        public static double Arrow(double x, double y, double degrees)
        {
            var a = degrees * Math.PI / 180.0;
            var side = (x * Math.Cos(a)) - (y * Math.Sin(a));
            var forward = (x * Math.Sin(a)) + (y * Math.Cos(a));
            var shaft = Math.Min(0.13 - Math.Abs(side), Math.Min(forward + 0.75, 0.2 - forward));
            var head = Math.Min(forward, (0.8 - forward) * 0.6 - (Math.Abs(side) * 0.77));
            return Solid(Math.Max(shaft, head));
        }

        /// <summary>Straight below the craft: a ring with a dot.</summary>
        public static double Below(double x, double y)
        {
            var radius = Math.Sqrt((x * x) + (y * y));
            return Solid(Math.Max(0.22 - radius, 0.1 - Math.Abs(radius - 0.6)));
        }

        /// <summary>How deep a point lies inside a box from one end to the other, with this half width.</summary>
        private static double Box(double along, double across, double from, double to, double half) =>
            Math.Min(Math.Min(along - from, to - along), half - Math.Abs(across));

        private static double Solid(double depth) => Math.Min(Math.Max((depth / Edge) + 0.5, 0.0), 1.0);
    }
}
