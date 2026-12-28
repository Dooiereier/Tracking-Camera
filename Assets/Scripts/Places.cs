namespace TrackingCamera
{
    using System;
    using System.Linq;
    using Assets.Scripts;
    using Assets.Scripts.Flight.GameView.Cameras;
    using ModApi.Craft;
    using ModApi.Flight.Sim;
    using UnityEngine;

    /// <summary>
    /// Puts the view at the pad or at a place around the craft, and goes back to the view before it on another planet.
    /// The camera stays where it is put until the next choice.
    /// </summary>
    internal sealed class Places
    {
        // Below this speed over the ground, in m/s, a craft has no clear direction of travel.
        private const double SlowestTravel = 30;

        // Lower than this, in m, a camera under the craft would be in the craft or its flame.
        private const double LowestForUnderneath = 500;

        private readonly CameraManagerScript _manager;
        private readonly TrackingCameraView _view;
        private readonly CameraMode _mode;
        private readonly LaunchPad _pad;
        private readonly CameraPlace _padPlace;
        private CameraMode _previous;

        public Places(CameraManagerScript manager, TrackingCameraView view, CameraMode mode, LaunchPad pad)
        {
            _manager = manager;
            _view = view;
            _mode = mode;
            _pad = pad;
            _padPlace = view.Place;
        }

        public bool IsSelected => _mode.IsSelected;

        /// <summary>Whether there is a craft over solid ground to stand around.</summary>
        public bool CanStandAround => Craft != null && Craft.Parent.PlanetData.HasTerrainPhysics;

        public bool CanStandUnderneath => CanStandAround && HeightOf(Craft) > LowestForUnderneath;

        public bool CanStandAtPad => Craft?.Parent.PlanetData.Name == _pad.PlanetName;

        private static ICraftNode Craft
        {
            get
            {
                var craft = Game.Instance.FlightScene?.CraftNode;
                return craft == null || craft.IsDestroyed || craft.Parent == null ? null : craft;
            }
        }

        /// <param name="degrees">Clockwise from the direction of travel.</param>
        public void StandAround(string name, double degrees)
        {
            if (!CanStandAround)
            {
                return;
            }

            var settings = ModSettings.Instance;
            var kilometers = settings.Far.Value ? settings.FarDistance.Value : settings.NearDistance.Value;
            var planet = Craft.Parent;
            var up = UpAt(Craft);
            var way = PlaceGeometry.Turn(up, Forward(Craft, up), degrees);
            Stand(CameraPlace.At($"{name}, {kilometers:0} km", planet, PlaceGeometry.Go(up, way, kilometers * 1000, planet.PlanetData.Radius)));
        }

        public void StandUnderneath()
        {
            if (CanStandUnderneath)
            {
                var up = UpAt(Craft);
                Stand(CameraPlace.At("Underneath", Craft.Parent, up, Forward(Craft, up)));
            }
        }

        public void StandAtPad()
        {
            if (CanStandAtPad)
            {
                Stand(_padPlace);
            }
        }

        private void BackToNormalView()
        {
            if (!_mode.IsSelected)
            {
                return;
            }

            // For a drood most of the game's views are switched off.
            var modes = _manager.CameraModes.Where(x => !ReferenceEquals(x, _mode) && x.CameraController.Enabled).ToList();
            var next = modes.Contains(_previous) ? _previous
                : modes.Contains(_manager.DefaultModes.ModeOrbitPlanetAligned) ? _manager.DefaultModes.ModeOrbitPlanetAligned
                : modes.FirstOrDefault();
            if (next != null)
            {
                _manager.SelectCameraMode(next, false, true);
            }
        }

        /// <summary>Each frame: keeps the view available where its place is, and notes which view comes before it.</summary>
        public void Update()
        {
            if (!_mode.IsSelected)
            {
                _previous = _manager.CameraModes.FirstOrDefault(x => x.IsSelected) ?? _previous;
                if (!_view.IsOnPlacePlanet && !ReferenceEquals(_view.Place, _padPlace) && CanStandAtPad)
                {
                    // Back at the pad's planet after a place on another one.
                    _view.StandAt(_padPlace);
                }
            }

            if (!_view.IsOnPlacePlanet)
            {
                if (_mode.IsSelected)
                {
                    BackToNormalView();
                    Game.Instance.FlightScene.FlightSceneUI.ShowMessage("The Tracking Camera stands on another planet.");
                }

                if (_view.Enabled)
                {
                    _view.SetEnabled(false, true);
                }
            }
            else if (!_view.Enabled)
            {
                // The game switches the other views off when a drood takes control.
                _view.SetEnabled(true, true);
            }
        }

        private static Vector3d UpAt(ICraftNode craft) => craft.Parent.PlanetVectorToSurfaceVector(craft.Position).normalized;

        /// <summary>Above the ground, or above the water where that is higher.</summary>
        private static double HeightOf(ICraftNode craft) =>
            craft.Parent.PlanetData.HasWater ? Math.Min(craft.AltitudeAboveTerrain, craft.Altitude) : craft.AltitudeAboveTerrain;

        /// <summary>The level direction of travel over the ground, else the launch heading, else east.</summary>
        private static Vector3d Forward(ICraftNode craft, Vector3d up)
        {
            // For a craft at rest in time warp the game gives the ground's own speed as the craft's.
            var travel = PlaceGeometry.Level(craft.SurfaceVelocity, up);
            if (craft.GroundedSurfaceVelocity == null && travel.magnitude > SlowestTravel)
            {
                return travel.normalized;
            }

            return PlaceGeometry.Heading(up, LaunchPad.HeadingOf(craft) ?? 90);
        }

        private void Stand(CameraPlace place)
        {
            _view.StandAt(place);
            if (!_view.Enabled)
            {
                _view.SetEnabled(true, true);
            }

            if (_mode.IsSelected)
            {
                Game.Instance.FlightScene.FlightSceneUI.ShowMessage($"{TrackingCameraView.ViewName}: {place.Name}");
            }
            else
            {
                _manager.SelectCameraMode(_mode, false, true);
            }

            Log.Info($"Camera position: {place.Name}, on {place.PlanetName}.");
        }
    }
}
