namespace TrackingCamera
{
    using System;
    using Assets.Scripts;
    using Assets.Scripts.Flight.GameView.Cameras;
    using ModApi.Craft;
    using ModApi.Flight.GameView;
    using ModApi.Flight.Sim;
    using UnityEngine;

    /// <summary>
    /// The camera view: stands at a fixed place on the ground, aims at the player's craft and zooms so
    /// that the craft keeps its size in the picture. The game calls <see cref="Update"/> each frame,
    /// also while paused, and once more right after it moves its origin, so every position here is kept
    /// in coordinates that turn with the planet and converted anew each time.
    /// </summary>
    internal sealed class TrackingCameraView : CameraController, ICameraTarget
    {
        public const string ViewName = "Tracking Camera";

        private const double EyeHeight = 2;

        // At 1x the craft's circle fills this share of the picture's height.
        private const float FrameShare = 0.6f;

        // In degrees. Smaller, and the picture's 32-bit positions start to shake visibly.
        private const float SmallestFieldOfView = 0.005f;

        // The near camera hands over to the far one at 10 km, or at 5 km with half the near clip distance.
        // The craft must never be at that seam: past SeamNearFrom it is moved to 5 km, before SeamFarFrom back.
        private const float SeamNearFrom = 7000f;
        private const float SeamFarFrom = 6000f;
        private const float ClipWithSeamFar = 1f;
        private const float ClipWithSeamNear = 0.5f;

        // Height above the ground below which the ground's detail is kept at the craft, not at the camera.
        private const double DetailToCameraFrom = 2500;
        private const double DetailToCraftFrom = 2000;

        private const float HorizonSeconds = 1f;
        private const float LongestStep = 0.1f;
        private const float WheelMin = 0.1f;
        private const float WheelMax = 10f;

        private readonly CraftSize _size = new CraftSize();
        private readonly LaunchPad _pad;
        private readonly Transform _focus;

        private IPlanetNode _planet;
        private Vector3d _spot;
        private float _distanceSetting = float.NaN;
        private float _bearingSetting = float.NaN;
        private Vector3d _craftSurfacePosition;
        private bool _seamNear;
        private bool _detailAtCraft = true;
        private float _wheel = 1f;
        private float _lost;
        private bool _justSelected = true;
        private float _lastTime;
        private Vector3 _lastUp = Vector3.up;
        private Vector3 _parentPosition;
        private Quaternion _parentRotation;

        public TrackingCameraView(CameraManagerScript manager, LaunchPad pad)
            : base(manager)
        {
            _pad = pad;
            _focus = new GameObject("TrackingCamera.Focus").transform;
            StaticTarget = this;
            KeepAboveWater = true;
            NearClipOverride = () => _seamNear ? ClipWithSeamNear : ClipWithSeamFar;
            SetEnabled(true, false);
        }

        public override string Type => ViewName;

        public override bool AllowDefault => false;

        public override float MinimumAgl => (float)EyeHeight;

        /// <summary>What the view looks at: the craft, or the place where it was lost.</summary>
        Transform ICameraTarget.CameraTarget => _focus;

        /// <summary>
        /// Where the game puts the ground's detail. It asks before the view's first update after being
        /// selected, when the craft's place here isn't known yet: the game's own target then.
        /// </summary>
        Vector3 ICameraTarget.CameraTargetPlanetPosition
        {
            get
            {
                if (_justSelected || !IsOnPadPlanet)
                {
                    return CameraManager.Target.CameraTargetPlanetPosition;
                }

                return _planet.SurfaceVectorToPlanetVector(_detailAtCraft ? _craftSurfacePosition : _spot).ToVector3();
            }
        }

        IOrbitNode ICameraTarget.OrbitNode => Game.Instance.FlightScene.CraftNode;

        public bool BelowHorizon { get; private set; }

        public float CraftRadius => _size.Radius;

        public bool DetailAtCraft => _detailAtCraft;

        public bool SeamNear => _seamNear;

        /// <summary>How far the game last lifted the camera out of the ground, in m.</summary>
        public double Lifted { get; private set; }

        public bool IsOnPadPlanet => GameView.PlanetNode?.PlanetData.Name == _pad.PlanetName;

        public override void OnSelected(int subMode)
        {
            base.OnSelected(subMode);

            // The game gives custom views the full shadow distance.
            IsCustom = true;

            // The camera's parent is where the last view left it. At rest it adds no rounding of its own.
            var parent = CameraTransform.parent;
            if (parent != null)
            {
                _parentPosition = parent.position;
                _parentRotation = parent.rotation;
            }

            _wheel = 1f;
            _justSelected = true;
        }

        public override void OnDeselected()
        {
            base.OnDeselected();
            IsCustom = false;
            var parent = CameraTransform.parent;
            if (parent != null)
            {
                parent.SetPositionAndRotation(_parentPosition, _parentRotation);
            }

            CameraManager.FieldOfView = CameraManager.FieldOfViewDefault;
        }

        public override void OnDestroy()
        {
            base.OnDestroy();
            if (_focus != null)
            {
                UnityEngine.Object.Destroy(_focus.gameObject);
            }
        }

        /// <summary>The mouse wheel: a factor on top of the zoom setting, until the view is left.</summary>
        public override void Zoom(float zoomPercentage)
        {
            if (zoomPercentage > 0f)
            {
                _wheel = Mathf.Clamp(_wheel / zoomPercentage, WheelMin, WheelMax);
            }
        }

        public override void Update(int frameCount)
        {
            base.Update(frameCount);
            if (!IsOnPadPlanet)
            {
                return;
            }

            // The game may update the view more than once in a frame: only the first call moves the easing on.
            var now = Time.unscaledTime;
            var seconds = Mathf.Min(now - _lastTime, LongestStep);
            _lastTime = now;

            UpdateSpot();
            FollowCraft(seconds);
            Lifted = 0;
            Place(GameView.ReferenceFrame.PlanetToFramePosition(_planet.SurfaceVectorToPlanetVector(_spot)));
            UpdateHorizon(seconds);
            AimAndZoom();
            _justSelected = false;
        }

        protected override void OnCameraBelowTerrain(Vector3 suggestedCameraFramePos, double distanceRaised)
        {
            Lifted = distanceRaised;
            if (IsOnPadPlanet)
            {
                Place(suggestedCameraFramePos);
                AimAndZoom();
            }
        }

        private void Place(Vector3 framePosition)
        {
            var parent = CameraTransform.parent;
            if (parent != null)
            {
                parent.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            }

            CameraTransform.position = framePosition;
            PlanetPosition = GameView.ReferenceFrame.FrameToPlanetPosition(framePosition);
        }

        private void UpdateSpot()
        {
            var settings = ModSettings.Instance;
            float distance = settings.Distance.Value;
            float bearing = settings.Bearing.Value;
            if (ReferenceEquals(_planet, GameView.PlanetNode) && distance == _distanceSetting && bearing == _bearingSetting)
            {
                return;
            }

            _planet = GameView.PlanetNode;
            _distanceSetting = distance;
            _bearingSetting = bearing;
            _spot = _pad.PointAt(_planet, distance * 1000.0, bearing, EyeHeight);
            var ground = _spot.magnitude - EyeHeight - _planet.PlanetData.Radius;
            Log.Info($"Camera placed {distance:0.00} km from the pad at {bearing:0} degrees, on ground {ground:0.0} m high.");
        }

        /// <summary>The craft's place and size. Without a craft, both stay as they were, fixed to the ground.</summary>
        private void FollowCraft(float seconds)
        {
            var frame = GameView.ReferenceFrame;
            var node = Game.Instance.FlightScene.CraftNode;
            var script = node?.CraftScript;
            var target = script as UnityEngine.Object != null && !node.IsDestroyed ? script.CameraTarget : null;
            if (target != null)
            {
                var position = target.position;
                _focus.position = position;
                _craftSurfacePosition = _planet.PlanetVectorToSurfaceVector(frame.FrameToPlanetPosition(position));
                if (_justSelected)
                {
                    _size.MeasureNow(script, position);
                }
                else
                {
                    _size.Update(script, position, seconds);
                }

                var height = node.AltitudeAboveTerrain;
                _detailAtCraft = height < (_detailAtCraft ? DetailToCameraFrom : DetailToCraftFrom);
            }
            else
            {
                _focus.position = frame.PlanetToFramePosition(_planet.SurfaceVectorToPlanetVector(_craftSurfacePosition));
            }
        }

        /// <summary>
        /// Whether the planet hides even the craft's top: the line from the camera to it goes below the
        /// height of the ground at the camera (or at the craft, if that is lower).
        /// </summary>
        private void UpdateHorizon(float seconds)
        {
            var craftHeight = _craftSurfacePosition.magnitude;
            var top = _craftSurfacePosition * ((craftHeight + _size.Radius) / craftHeight);
            var globe = Math.Min(_spot.magnitude - EyeHeight, craftHeight - _size.Radius);
            var line = top - _spot;
            var along = -Vector3d.Dot(_spot, line) / line.sqrMagnitude;
            BelowHorizon = along > 0 && along < 1 && (_spot + line * along).magnitude < globe;

            var wanted = BelowHorizon ? 1f : 0f;
            _lost = _justSelected ? wanted : Mathf.MoveTowards(_lost, wanted, seconds / HorizonSeconds);
        }

        private void AimAndZoom()
        {
            var eye = CameraTransform.position;
            var toCraft = _focus.position - eye;
            var distance = Mathf.Max(toCraft.magnitude, 0.1f);
            var direction = toCraft / distance;
            var up = GameView.ReferenceFrame.PlanetToFrameVector(PlanetPosition.normalized);

            // The horizon is a hair below level at this height, so level is where a hidden craft went.
            var hidden = Mathf.SmoothStep(0f, 1f, _lost);
            var level = Vector3.ProjectOnPlane(direction, up);
            if (hidden > 0f && level.sqrMagnitude > 1e-6f)
            {
                direction = Vector3.Slerp(direction, level.normalized, hidden).normalized;
            }

            // Straight overhead "up" says nothing about the picture's turn: keep the last one.
            if (Mathf.Abs(Vector3.Dot(direction, up)) > 0.9999f)
            {
                up = _lastUp;
            }

            CameraTransform.rotation = Quaternion.LookRotation(direction, up);
            _lastUp = CameraTransform.up;

            _seamNear = distance > (_seamNear ? SeamFarFrom : SeamNearFrom);
            CameraManager.FieldOfView = FieldOfView(distance, hidden);
        }

        private float FieldOfView(float distance, float hidden)
        {
            var widest = CameraManager.FieldOfViewDefault;
            var zoom = ModSettings.Instance.Zoom.Value * _wheel;
            var framed = 2f * Mathf.Atan(_size.Radius / (FrameShare * distance * zoom)) * Mathf.Rad2Deg;
            framed = Mathf.Clamp(framed, SmallestFieldOfView, widest);

            // Eased by ratio, so that widening looks even from any zoom.
            return framed * Mathf.Pow(widest / framed, hidden);
        }
    }
}
