namespace TrackingCamera
{
    using System;
    using Assets.Scripts;
    using Assets.Scripts.Flight.GameView.Cameras;
    using ModApi.Craft;
    using ModApi.Craft.Parts;
    using ModApi.Flight.GameView;
    using ModApi.Flight.Sim;
    using UnityEngine;

    /// <summary>
    /// The camera view: stands at a fixed place on the ground, aims at the player's craft and zooms so
    /// that a craft of the same size stays as large in the picture. The game calls <see cref="Update"/> each frame,
    /// also while paused, and once more right after it moves its origin, so every position here is kept
    /// in coordinates that turn with the planet and converted anew each time.
    /// </summary>
    internal sealed class TrackingCameraView : CameraController, ICameraTarget
    {
        public const string ViewName = "Tracking Camera";

        private const double EyeHeight = 3;

        // At 1x the craft's circle fills this share of the picture's height.
        private const float FrameShare = 0.6f;

        // In degrees: a picture 2 m high at 100 km. Smaller, and the picture's 32-bit positions shake too much.
        private const float SmallestFieldOfView = 0.001f;

        private const float SmallestZoom = 0.01f;
        private const float LargestZoom = 1000f;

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

        // Sines of the height above the horizon between which a picture looking up turns upright: 30 and 60 degrees.
        private const float UprightBelow = 0.5f;
        private const float TopHeldAbove = 0.866f;

        private readonly CraftSize _size = new CraftSize();
        private readonly FocusPoint _focusPoint = new FocusPoint();
        private readonly Composition _composition = new Composition();
        private readonly OperatedCamera _operator = new OperatedCamera(new System.Random());
        private readonly Transform _focus;

        private IPlanetNode _planet;
        private Vector3d _spot;
        private float _distanceSetting = float.NaN;
        private float _bearingSetting = float.NaN;
        private Vector3d _craftSurfacePosition;
        private Vector3 _aim;
        private bool _seamNear;
        private bool _detailAtCraft = true;
        private float _lost;
        private bool _justSelected = true;
        private bool _fit = true;
        private float _framedRadius = 1f;
        private bool _atWidest;
        private bool _recentering;
        private float _lastTime;
        private float _operatorSeconds;
        private IPartScript _operatorPart;
        private Vector3 _lastUp = Vector3.up;
        private float _turn;
        private Vector3 _parentPosition;
        private Quaternion _parentRotation;

        public TrackingCameraView(CameraManagerScript manager, CameraPlace place)
            : base(manager)
        {
            Place = place;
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
                if (_justSelected || !IsOnPlacePlanet)
                {
                    return CameraManager.Target.CameraTargetPlanetPosition;
                }

                return _planet.SurfaceVectorToPlanetVector(_detailAtCraft ? _craftSurfacePosition : _spot).ToVector3();
            }
        }

        IOrbitNode ICameraTarget.OrbitNode => Game.Instance.FlightScene.CraftNode;

        /// <summary>Where the camera stands.</summary>
        public CameraPlace Place { get; private set; }

        /// <summary>How much larger the picture is than when the craft was fitted in it.</summary>
        public float ZoomFactor { get; private set; } = 1f;

        /// <summary>From -1 (wider, fast) to 1 (closer, fast).</summary>
        public float ZoomLever { get; set; }

        /// <summary>The craft gets smaller from here on: a narrower view would shake.</summary>
        public bool AtMaximumZoom { get; private set; }

        public bool BelowHorizon { get; private set; }

        public float CraftRadius => _size.Radius;

        public bool DetailAtCraft => _detailAtCraft;

        public bool SeamNear => _seamNear;

        /// <summary>How far the game last lifted the camera out of the ground, in m.</summary>
        public double Lifted { get; private set; }

        public bool IsOnPlacePlanet => GameView.PlanetNode?.PlanetData.Name == Place.PlanetName;

        /// <summary>Moves the camera at once, like a cut in a film.</summary>
        public void StandAt(CameraPlace place)
        {
            Place = place;
            _planet = null;
            _turn = 0f;
            _justSelected = true;
        }

        /// <summary>
        /// Fits the craft as it is now in the picture. Apart from the first time in a flight this happens only
        /// when asked for: staging, or the other craft the game may make the player's then, keeps the zoom.
        /// </summary>
        public void FitCraft()
        {
            ZoomFactor = 1f;
            _fit = true;
            CenterFocus();
        }

        public bool IsFocusMoved => _focusPoint.IsMoved || _composition.IsMoved;

        /// <summary>Where the player put the aim point in the picture, in shares of its height from the middle.</summary>
        public Vector2 Composed => _composition.Offset;

        /// <summary>Aims at another point of the craft, so many m to the right and up in the picture.</summary>
        public void MoveFocus(float right, float up) =>
            _focusPoint.Move((CameraTransform.right * right) + (CameraTransform.up * up));

        /// <summary>Keeps moving the focus that way until it is called with zero.</summary>
        public void HoldFocus(Vector2 direction) => _composition.Held = direction;

        public void CenterFocus()
        {
            _focusPoint.Center();
            _composition.Center();
        }

        /// <summary>Where the view should aim for the craft's present position.</summary>
        public Vector3 AimAt(ICraftScript craft) => _focusPoint.Follow(craft, craft.CameraTarget.position, 0f);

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

            _justSelected = true;
            _recentering = false;
        }

        public override void OnDeselected()
        {
            base.OnDeselected();
            IsCustom = false;
            ZoomLever = 0f;
            HoldFocus(Vector2.zero);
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

        /// <summary>The mouse wheel, from the game: just below 1 is closer, just above 1 wider.</summary>
        public override void Zoom(float zoomPercentage)
        {
            if (zoomPercentage > 0f)
            {
                SetZoom(ZoomFactor / zoomPercentage);
            }
        }

        /// <summary>
        /// The game has just moved its origin and calls <see cref="Update"/> right after this. The craft has
        /// moved with the origin by then, but its colliders follow only at the end of the game's recentring.
        /// </summary>
        public override void OnReferenceFrameRecentered(IReferenceFrame referenceFrame, Vector3d positionDelta, Vector3d velocityDelta)
        {
            base.OnReferenceFrameRecentered(referenceFrame, positionDelta, velocityDelta);
            _recentering = true;
        }

        public override void Update(int frameCount)
        {
            base.Update(frameCount);
            var recentering = _recentering;
            _recentering = false;
            if (!IsOnPlacePlanet)
            {
                return;
            }

            // The update inside a recentring may come at any point of a frame, or in a physics step, which has
            // its own clock. It only places, aims and zooms; the normal updates measure and move the easing on.
            var seconds = 0f;
            if (!recentering)
            {
                var now = Time.unscaledTime;
                _operatorSeconds = now - _lastTime;
                seconds = Mathf.Min(_operatorSeconds, LongestStep);
                _lastTime = now;
                SetZoom(PlaceGeometry.Zoom(ZoomFactor, ZoomLever, Mathf.Max(seconds, 0f), ModSettings.Instance.LeverSpeed.Value));
            }

            UpdateSpot();
            var metres = _composition.Update(Mathf.Max(seconds, 0f), DistanceToTarget * PictureHeight(CameraManager.FieldOfView), (float)Screen.width / Screen.height);
            if (metres != Vector2.zero)
            {
                MoveFocus(metres.x, metres.y);
            }

            FollowCraft(seconds, !recentering);
            Lifted = 0;
            MoveTo(GameView.ReferenceFrame.PlanetToFramePosition(_planet.SurfaceVectorToPlanetVector(_spot)));
            UpdateHorizon(seconds);
            AimAndZoom();

            // Still to be measured as a whole if this was a recentring.
            _justSelected &= recentering;
        }

        protected override void OnCameraBelowTerrain(Vector3 suggestedCameraFramePos, double distanceRaised)
        {
            Lifted = distanceRaised;
            if (IsOnPlacePlanet)
            {
                MoveTo(suggestedCameraFramePos);
                AimAndZoom();
            }
        }

        private void SetZoom(float zoom)
        {
            // Past what the picture can show, the way back would first have to undo what nobody saw.
            if ((AtMaximumZoom && zoom > ZoomFactor) || (_atWidest && zoom < ZoomFactor))
            {
                return;
            }

            ZoomFactor = Mathf.Clamp(zoom, SmallestZoom, LargestZoom);
        }

        private void MoveTo(Vector3 framePosition)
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
            _spot = Place.PointOn(_planet, EyeHeight);
        }

        /// <summary>The craft's place and size. Without a craft, both stay as they were, fixed to the ground.</summary>
        private void FollowCraft(float seconds, bool measure)
        {
            var frame = GameView.ReferenceFrame;
            var node = Game.Instance.FlightScene.CraftNode;
            var script = node?.CraftScript;
            var target = script as UnityEngine.Object != null && !node.IsDestroyed ? script.CameraTarget : null;
            if (target != null)
            {
                var position = target.position;
                _focus.position = position;
                if (_justSelected)
                {
                    _focusPoint.Settle();
                    _operator.Cut();
                }

                var operated = ModSettings.Instance.Operated.Value;
                _focusPoint.Hesitation = operated ? OperatedCamera.Hesitation : 0f;
                _focusPoint.RefocusSeconds = operated ? OperatedCamera.RefocusSeconds : FocusPoint.NormalRefocusSeconds;
                _aim = _focusPoint.Follow(script, position, seconds);
                _craftSurfacePosition = _planet.PlanetVectorToSurfaceVector(frame.FrameToPlanetPosition(position));
                if (measure && _justSelected)
                {
                    _size.MeasureNow(script, position);
                }
                else if (measure)
                {
                    _size.Update(script, position, seconds);
                }

                if (measure && _fit)
                {
                    _framedRadius = _size.Radius;
                    _fit = false;
                }

                var height = node.AltitudeAboveTerrain;
                _detailAtCraft = height < (_detailAtCraft ? DetailToCameraFrom : DetailToCraftFrom);
            }
            else
            {
                _focus.position = frame.PlanetToFramePosition(_planet.SurfaceVectorToPlanetVector(_craftSurfacePosition));
                _aim = _focus.position;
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
            var toCraft = _aim - eye;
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

            CameraTransform.rotation = KeepTop(Quaternion.LookRotation(direction, up), direction);
            _lastUp = CameraTransform.up;

            _seamNear = distance > (_seamNear ? SeamFarFrom : SeamNearFrom);
            Operate();
            var view = FieldOfView(distance * _operator.ZoomDistance, hidden);
            CameraManager.FieldOfView = view;

            // The craft to the right of the middle is the camera turned to the left; above it, turned down.
            var offset = (_composition.Offset + _operator.Offset) * PictureHeight(view);
            if (offset != Vector2.zero)
            {
                var down = Mathf.Atan(offset.y);
                CameraTransform.rotation *= Quaternion.Euler(down * Mathf.Rad2Deg, -Mathf.Atan(offset.x * Mathf.Cos(down)) * Mathf.Rad2Deg, 0f);
            }
        }

        /// <summary>Lets the operator's time go on, once per normal update. The camera must aim exactly here.</summary>
        private void Operate()
        {
            var seconds = _operatorSeconds;
            _operatorSeconds = 0f;
            if (seconds <= 0f)
            {
                return;
            }

            // Follows the command pod's movement: the aim itself also moves when it glides to another point.
            var part = _focusPoint.Part;
            var known = part as UnityEngine.Object != null;
            var toCraft = (known ? part.Transform.position : _aim) - CameraTransform.position;
            var distance = Mathf.Max(toCraft.magnitude, 0.1f);
            var direction = ToSurface(toCraft / distance);
            var time = Game.Instance.FlightScene.TimeManager;
            if (time.Paused || !ReferenceEquals(part, _operatorPart))
            {
                _operatorPart = part;
                _operator.Hold(direction, distance);
                return;
            }

            var settings = ModSettings.Instance;
            _operator.Follow(
                direction,
                ToSurface(CameraTransform.right),
                ToSurface(CameraTransform.up),
                PictureHeight(CameraManager.FieldOfView),
                distance,
                seconds,
                settings.OperatedStrength.Value,
                settings.Operated.Value && !time.CurrentMode.WarpMode);
        }

        private Vector3d ToSurface(Vector3 frameVector) =>
            _planet.PlanetVectorToSurfaceVector(GameView.ReferenceFrame.FrameToPlanetVector(frameVector));

        /// <summary>At a distance of 1.</summary>
        private static float PictureHeight(float fieldOfView) => 2f * Mathf.Tan(0.5f * Mathf.Deg2Rad * fieldOfView);

        /// <summary>
        /// Looking up from underneath, the chosen direction stays at the top of the picture. Towards the
        /// horizon that would end upside down, so on the way there the picture turns upright.
        /// </summary>
        private Quaternion KeepTop(Quaternion upright, Vector3 direction)
        {
            if (Place.Top == null)
            {
                return upright;
            }

            var frame = GameView.ReferenceFrame;
            var height = Vector3.Dot(direction, frame.PlanetToFrameVector(PlanetPosition.normalized));
            var share = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(UprightBelow, TopHeldAbove, height));
            var held = Quaternion.LookRotation(direction, frame.PlanetToFrameVector(_planet.SurfaceVectorToPlanetVector(Place.Top.Value)));
            _turn = PlaceGeometry.KeepTurning(_turn, Vector3.SignedAngle(upright * Vector3.up, held * Vector3.up, direction), share);
            return share <= 0f ? upright : share >= 1f ? held : Quaternion.AngleAxis(_turn * share, direction) * upright;
        }

        private float FieldOfView(float distance, float hidden)
        {
            var widest = CameraManager.FieldOfViewDefault;
            var framed = 2f * Mathf.Atan(_framedRadius / (FrameShare * distance * ZoomFactor)) * Mathf.Rad2Deg;
            AtMaximumZoom = framed < SmallestFieldOfView;
            _atWidest = framed > widest;
            framed = Mathf.Clamp(framed, SmallestFieldOfView, widest);

            // Eased by ratio, so that widening looks even from any zoom.
            return framed * Mathf.Pow(widest / framed, hidden);
        }
    }
}
