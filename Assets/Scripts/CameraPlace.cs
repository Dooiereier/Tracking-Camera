namespace TrackingCamera
{
    using System;
    using Assets.Scripts;
    using ModApi.Flight.Sim;
    using UnityEngine;

    /// <summary>Where the camera stands: a fixed point on the ground of one planet.</summary>
    internal sealed class CameraPlace
    {
        private readonly Func<IPlanetNode, double, Vector3d> _point;

        private CameraPlace(string name, string planetName, Func<IPlanetNode, double, Vector3d> point)
        {
            Name = name;
            PlanetName = planetName;
            _point = point;
        }

        public string Name { get; }

        public string PlanetName { get; }

        /// <summary>For looking straight up: the level direction at the top of the picture, in coordinates that turn with the planet.</summary>
        public Vector3d? Top { get; private set; }

        /// <summary>The place set by the distance and bearing from the pad; it moves when those settings do.</summary>
        public static CameraPlace FromPad(LaunchPad pad) =>
            new CameraPlace("Pad", pad.PlanetName, (planet, height) => pad.PointAt(planet, ModSettings.Instance.Distance.Value * 1000.0, ModSettings.Instance.Bearing.Value, height));

        /// <param name="direction">From the planet's centre, in coordinates that turn with it.</param>
        public static CameraPlace At(string name, IPlanetNode planet, Vector3d direction, Vector3d? top = null) =>
            new CameraPlace(name, planet.PlanetData.Name, (node, height) => LaunchPad.GroundPoint(node, direction, height)) { Top = top };

        /// <summary>The camera's point at a height above the ground or the water, in coordinates that turn with the planet.</summary>
        public Vector3d PointOn(IPlanetNode planet, double height) => _point(planet, height);
    }
}
