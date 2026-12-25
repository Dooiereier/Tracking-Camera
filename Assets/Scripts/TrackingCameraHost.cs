namespace TrackingCamera
{
    using Assets.Scripts;
    using Assets.Scripts.Flight.GameView.Cameras;
    using ModApi.Flight;
    using ModApi.GameLoop;
    using ModApi.GameLoop.Interfaces;
    using UnityEngine;

    /// <summary>
    /// One object per flight scene: adds the view to the game's list once the scene is ready, keeps it
    /// available, and writes the prototype's measurements to the log.
    /// </summary>
    internal sealed class TrackingCameraHost : MonoBehaviourBase, IFlightUpdate, IFlightLateUpdate
    {
        private const float LogSeconds = 2f;

        private static TrackingCameraHost _current;

        private TrackingCameraView _view;
        private CameraMode _mode;
        private bool _failed;
        private float _lastLog;
        private int _frames;
        private float _slowest;
        private float _largestShift;

        public static void CreateIfInFlight()
        {
            if (Game.InFlightScene && _current == null)
            {
                _current = new GameObject("TrackingCamera").AddComponent<TrackingCameraHost>();
            }
        }

        public void FlightUpdate(in FlightFrameData frame)
        {
            if (_failed)
            {
                return;
            }

            if (_view == null)
            {
                Install();
                return;
            }

            var manager = CameraManagerScript.Instance;
            if (manager == null)
            {
                return;
            }

            if (!_view.IsOnPadPlanet)
            {
                if (_mode.IsSelected)
                {
                    manager.SelectCameraMode(manager.DefaultModes.ModeOrbitPlanetAligned, false);
                    Game.Instance.FlightScene.FlightSceneUI.ShowMessage("The Tracking Camera's launch pad is on another planet.");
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

        public void FlightLateUpdate(in FlightFrameData frame)
        {
            if (_view == null || !_mode.IsSelected)
            {
                return;
            }

            Measure();
            if (Time.unscaledTime >= _lastLog + LogSeconds)
            {
                WriteLog();
            }
        }

        private void Install()
        {
            var manager = CameraManagerScript.Instance;
            var flight = Game.Instance.FlightScene;
            var craft = flight?.CraftNode;
            if (manager == null || manager.CurrentCameraController == null || craft?.CraftScript == null || craft.Parent == null)
            {
                return;
            }

            try
            {
                var pad = LaunchPad.Find(craft, flight.FlightState.Time);
                var view = new TrackingCameraView(manager, pad);
                _mode = manager.AddCameraMode(new CameraMode(TrackingCameraView.ViewName, view, 0) { IsHidden = false });
                _view = view;
                craft.Parent.GetSurfaceCoordinates(pad.Direction, out var latitude, out var longitude);
                Log.Info($"View added. Pad on {pad.PlanetName} at {latitude * Mathf.Rad2Deg:0.0000}, {longitude * Mathf.Rad2Deg:0.0000}: {pad.Source}.");
                ViewButton.Connect(_mode);
            }
            catch (System.Exception e)
            {
                _failed = true;
                Debug.LogException(e);
                Log.Warning("Couldn't add the view.");
            }
        }

        /// <summary>How far the craft moved in the picture after the view aimed at it, as a share of the picture's height.</summary>
        private void Measure()
        {
            _frames++;
            _slowest = Mathf.Max(_slowest, Time.unscaledDeltaTime);
            var craft = Game.Instance.FlightScene.CraftNode;
            var target = craft?.CraftScript as Object != null && !craft.IsDestroyed ? craft.CraftScript.CameraTarget : null;
            if (target != null && !_view.BelowHorizon)
            {
                var camera = CameraManagerScript.Instance.CameraTransform;
                var local = camera.InverseTransformPoint(target.position);
                var height = 2f * local.z * Mathf.Tan(0.5f * Mathf.Deg2Rad * CameraManagerScript.Instance.FieldOfView);
                _largestShift = Mathf.Max(_largestShift, new Vector2(local.x, local.y).magnitude / height);
            }
        }

        private void WriteLog()
        {
            var flight = Game.Instance.FlightScene;
            var craft = flight.CraftNode;
            var frame = flight.ViewManager.GameView.ReferenceFrame;
            var fps = _frames / Mathf.Max(Time.unscaledTime - _lastLog, 0.01f);
            Log.Info($"craft {_view.DistanceToTarget / 1000f:0.000} km away, {craft.AltitudeAboveTerrain:0} m above ground, radius {_view.CraftRadius:0.0} m (game's: {craft.CraftBoundsRadius ?? 0f:0.0})"
                + $" | view {CameraManagerScript.Instance.FieldOfView:0.0000} deg, largest shift {_largestShift * 100f:0.00}% of the picture"
                + $" | ground detail at the {(_view.DetailAtCraft ? "craft" : "camera")}, seam {(_view.SeamNear ? 5 : 10)} km, lifted {_view.Lifted:0.00} m"
                + $" | {(_view.BelowHorizon ? "below the horizon" : "in sight")}, origin {(frame.IsSurfaceLocked ? "on the ground" : "moving")}"
                + $" | {fps:0} fps, slowest frame {_slowest * 1000f:0} ms");
            _lastLog = Time.unscaledTime;
            _frames = 0;
            _slowest = 0f;
            _largestShift = 0f;
        }
    }
}
