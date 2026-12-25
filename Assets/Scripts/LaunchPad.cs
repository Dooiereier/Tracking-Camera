namespace TrackingCamera
{
    using System;
    using System.Collections.Generic;
    using Assets.Scripts;
    using ModApi.Craft;
    using ModApi.Flight.Sim;
    using ModApi.State;
    using UnityEngine;

    /// <summary>
    /// The place the camera's distance and bearing count from: a direction from the planet's centre,
    /// in coordinates that turn with the planet.
    /// </summary>
    internal sealed class LaunchPad
    {
        // A flight is new when the scene starts this close to the craft's launch time (game seconds).
        private const double NewLaunchSeconds = 5;

        // Start points of this game session, by craft and launch time: a quickload rebuilds the scene.
        private static readonly Dictionary<string, LaunchPad> Launches = new Dictionary<string, LaunchPad>();

        private LaunchPad(IPlanetNode planet, Vector3d surfacePosition, string source)
        {
            PlanetName = planet.PlanetData.Name;
            Direction = surfacePosition.normalized;
            Source = source;
        }

        public string PlanetName { get; }

        public Vector3d Direction { get; }

        /// <summary>How the pad was found, for the log.</summary>
        public string Source { get; }

        /// <summary>
        /// The pad for the craft as the flight scene starts: its start point as seen in this session, else
        /// the launch site in its save data, else the ground straight below it.
        /// </summary>
        public static LaunchPad Find(ICraftNode craft, double time)
        {
            var planet = craft.Parent;
            var below = new LaunchPad(planet, planet.PlanetVectorToSurfaceVector(craft.Position), "the ground below the craft");
            foreach (var launch in craft.InitialCraftNodeData)
            {
                var key = $"{launch.NodeId}|{launch.LaunchTime:F2}|{launch.Name}";
                if (Math.Abs(time - launch.LaunchTime) < NewLaunchSeconds)
                {
                    Launches[key] = new LaunchPad(planet, below.Direction, "the start point seen earlier in this session");
                    return new LaunchPad(planet, below.Direction, "the craft's start point (new launch)");
                }

                if (Launches.TryGetValue(key, out var seen) && seen.PlanetName == below.PlanetName)
                {
                    return seen;
                }

                var site = FindSite(launch, below.PlanetName);
                if (site != null)
                {
                    return new LaunchPad(planet, SurfacePosition(planet, site), $"the saved launch site '{site.Name}'");
                }
            }

            return below;
        }

        /// <summary>
        /// The point on the ground (or the water) at a distance and bearing from the pad,
        /// <paramref name="height"/> above it, in coordinates that turn with the planet.
        /// </summary>
        public Vector3d PointAt(IPlanetNode planet, double distance, double bearingDegrees, double height)
        {
            // East and north as the game's own flight data defines them.
            var east = Vector3d.Cross(Direction, Vector3d.up).normalized;
            var north = Vector3d.Cross(east, Direction).normalized;
            var bearing = bearingDegrees * Math.PI / 180;
            var angle = distance / planet.PlanetData.Radius;
            var ahead = north * Math.Cos(bearing) + east * Math.Sin(bearing);
            planet.GetSurfaceCoordinates(Direction * Math.Cos(angle) + ahead * Math.Sin(angle), out var latitude, out var longitude);
            return planet.GetSurfacePosition(latitude, longitude, AltitudeType.AboveGroundLevel, height);
        }

        private static LaunchLocation FindSite(InitialCraftNodeData launch, string planetName)
        {
            if (launch.LaunchPlanetName != planetName || launch.LaunchLocationType != LaunchLocationType.SurfaceLockedGround)
            {
                return null;
            }

            foreach (var site in Game.Instance.GameState.LaunchLocations)
            {
                if (site.Name == launch.LaunchLocationName && site.PlanetName == planetName
                    && site.LocationType == LaunchLocationType.SurfaceLockedGround)
                {
                    return site;
                }
            }

            return null;
        }

        private static Vector3d SurfacePosition(IPlanetNode planet, LaunchLocation site) =>
            planet.GetSurfacePosition(site.Latitude * Math.PI / 180, site.Longitude * Math.PI / 180, AltitudeType.AboveGroundLevel, 0);
    }
}
