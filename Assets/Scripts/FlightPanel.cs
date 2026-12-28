namespace TrackingCamera
{
    using System;
    using Assets.Scripts;
    using ModApi.Settings.Core;
    using ModApi.Ui.Inspector;
    using UnityEngine;

    /// <summary>
    /// The panel behind the flight button: the camera's positions, its zoom and aim, and the settings. The compact one
    /// has only the zoom slider and the focus arrows. It is a panel of its own, because the game remembers a size
    /// per panel: resizing the compact one would leave the full one just as low.
    /// </summary>
    internal sealed class FlightPanel
    {
        // In m, per press of a focus arrow.
        private const float FocusStep = 0.5f;

        private readonly TrackingCameraView _view;
        private readonly Places _places;
        private IInspectorPanel _panel;
        private bool _compact;

        // Where the panel was last, full or compact; null before that, for where the game remembers it.
        private InspectorPanelCreationInfo.InspectorPanelRestoreState _spot;

        public FlightPanel(TrackingCameraView view, Places places)
        {
            _view = view;
            _places = places;
        }

        public void Toggle()
        {
            if (_panel != null)
            {
                _panel.Close();
                return;
            }

            Open();
        }

        /// <summary>
        /// Each frame. Changes to the other panel when Compact was switched: not at the click itself, since that
        /// would remove the switch while it is still handling the click.
        /// </summary>
        public void Update()
        {
            if (_panel != null && _compact != ModSettings.Instance.Compact.Value)
            {
                _panel.Close();
                Open();
            }
        }

        private void Open()
        {
            _compact = ModSettings.Instance.Compact.Value;
            var model = new InspectorModel(_compact ? "TrackingCameraCompact" : "TrackingCamera", TrackingCameraView.ViewName);
            model.Add(CompactSwitch());
            if (_compact)
            {
                model.Add(Lever());
                foreach (var row in FocusRows())
                {
                    model.Add(row);
                }
            }
            else
            {
                AddPlaces(model);
                AddZoom(model);
                AddFocus(model);
                AddOperator(model);
                AddSettings(model);
            }

            _panel = Game.Instance.UserInterface.CreateInspectorPanel(model, new InspectorPanelCreationInfo(_spot)
            {
                StartPosition = InspectorPanelCreationInfo.InspectorStartPosition.UpperRight,
                StartOffset = new Vector2(-220f, -80f),
                Resizable = true,
                PanelWidth = _compact ? 250 : 330,
                PanelMaxHeight = 0.8f,
            });
            _panel.Closed += OnClosed;
            FlightButton.ShowToggled(true);
        }

        private static ToggleModel CompactSwitch()
        {
            var compact = ModSettings.Instance.Compact;
            return new ToggleModel("Compact", () => compact.Value, value => compact.UpdateAndCommit(value), "On: only the zoom slider and the focus arrows. Off: everything.");
        }

        private static IconButtonRowModel Row(params IconButtonModel[] buttons)
        {
            var row = new IconButtonRowModel();
            foreach (var button in buttons)
            {
                row.Add(button);
            }

            return row;
        }

        private static TextButtonModel Button(string label, Action clicked, Func<bool> enabled)
        {
            // The panel doesn't grey out text buttons itself.
            UnityEngine.UI.Button button = null;
            var model = new TextButtonModel(label, _ => clicked(), null, null);
            model.ElementCreated += element => button = element.GameObject.GetComponentInChildren<UnityEngine.UI.Button>(true);
            model.UpdateAction = _ =>
            {
                if (button != null)
                {
                    button.interactable = enabled();
                }
            };
            return model;
        }

        private static SliderModel Slider(string label, NumericSetting<float> setting, string tooltip) =>
            new SliderModel(label, () => setting.Value, value => Change(setting, value), setting.Min, setting.Max, false, false)
            {
                ValueFormatter = value => setting.GetDisplayValue(Round(setting, value)),
                Tooltip = tooltip,
            };

        /// <summary>For a wide range: each part of the way multiplies the value, so short distances get fine steps.</summary>
        private static SliderModel RatioSlider(string label, NumericSetting<float> setting, string tooltip)
        {
            float FromSlider(float value) => Round(setting, Mathf.Pow(10f, value));
            return new SliderModel(label, () => Mathf.Log10(setting.Value), value => Change(setting, FromSlider(value)), Mathf.Log10(setting.Min), Mathf.Log10(setting.Max), false, false)
            {
                ValueFormatter = value => setting.GetDisplayValue(FromSlider(value)),
                Tooltip = tooltip,
            };
        }

        private static float Round(NumericSetting<float> setting, float value) =>
            Mathf.Clamp(Mathf.Round(value / setting.Step) * setting.Step, setting.Min, setting.Max);

        private static void Change(NumericSetting<float> setting, float value)
        {
            var rounded = Round(setting, value);
            if (Mathf.Abs(rounded - setting.Value) > setting.Step * 0.01f)
            {
                setting.UpdateAndCommit(rounded);
            }
        }

        private void AddPlaces(InspectorModel model)
        {
            var settings = ModSettings.Instance;
            var group = new GroupModel("Position");
            group.Add(Row(
                Around("Forward left", 315, () => settings.ForwardAngle.Value - 90f),
                Around("Forward", 0, () => 0f),
                Around("Forward right", 45, () => 90f - settings.ForwardAngle.Value)));
            group.Add(Row(
                Around("Abeam left", 270, () => -90f),
                Place("Underneath, looking up", Icons.Below, _places.StandUnderneath, () => _places.CanStandUnderneath),
                Around("Abeam right", 90, () => 90f)));
            group.Add(Row(
                Around("Aft left", 225, () => -90f - settings.AftAngle.Value),
                Around("Aft", 180, () => 180f),
                Around("Aft right", 135, () => 90f + settings.AftAngle.Value)));
            group.Add(new ToggleModel("Far", () => settings.Far.Value, value => settings.Far.UpdateAndCommit(value), "Off: the arrows use the near distance. On: the far distance."));
            group.Add(Button("Pad", _places.StandAtPad, () => _places.CanStandAtPad));
            model.AddGroup(group);
        }

        private void AddZoom(InspectorModel model)
        {
            var group = new GroupModel("Zoom");
            group.Add(Lever());
            group.Add(Button("Fit Craft", _view.FitCraft, () => _places.IsSelected));
            model.AddGroup(group);
        }

        // Without any text: what it does shows in the picture.
        private SliderModel Lever()
        {
            var lever = new SliderModel(string.Empty, () => _view.ZoomLever, value => _view.ZoomLever = _places.IsSelected ? value : 0f, -1f, 1f, false, false)
            {
                Style = SliderModel.SliderStyle.Bipolar,
                ValueFormatter = _ => string.Empty,
                Tooltip = "Hold to the right for closer, to the left for wider. Further is faster. Let go to keep the zoom.",
            };
            lever.OnSliderAdjustmentEnded += _ => _view.ZoomLever = 0f;
            return lever;
        }

        private void AddFocus(InspectorModel model)
        {
            var group = new GroupModel("Focus");
            foreach (var row in FocusRows())
            {
                group.Add(row);
            }

            model.AddGroup(group);
        }

        private IconButtonRowModel[] FocusRows() => new[]
        {
            Row(Focus("Up left", 315, -1f, 1f), Focus("Up", 0, 0f, 1f), Focus("Up right", 45, 1f, 1f)),
            Row(
                Focus("Left", 270, -1f, 0f),
                Place("Back to the craft's center", Icons.Below, _view.CenterFocus, () => _places.IsSelected && _view.IsFocusMoved),
                Focus("Right", 90, 1f, 0f)),
            Row(Focus("Down left", 225, -1f, -1f), Focus("Down", 180, 0f, -1f), Focus("Down right", 135, 1f, -1f)),
        };

        /// <param name="arrow">Where the arrow points, clockwise from up.</param>
        private IconButtonModel Focus(string name, int arrow, float right, float up)
        {
            // As far and as fast on a diagonal as straight.
            var way = new Vector2(right, up).normalized;
            var button = Place($"{name} {FocusStep:0.0} m. Hold to keep moving, faster after {Composition.FasterAfter:0} seconds", Icons.Arrow(arrow), () => { }, () => _places.IsSelected);
            button.ElementCreated += element =>
            {
                var hold = element.GameObject.AddComponent<HoldButton>();
                hold.Pressed = () =>
                {
                    if (_places.IsSelected)
                    {
                        _view.MoveFocus(way.x * FocusStep, way.y * FocusStep);
                        _view.HoldFocus(way);
                    }
                };
                hold.Released = () => _view.HoldFocus(Vector2.zero);
            };
            return button;
        }

        private void AddOperator(InspectorModel model)
        {
            var settings = ModSettings.Instance;
            var group = new GroupModel("Camera Drift");
            group.Add(new ToggleModel("Drift", () => settings.Operated.Value, value => settings.Operated.UpdateAndCommit(value), "On: the craft drifts slowly in the picture and the camera falls behind a little when it speeds up, as if someone aims it by hand. Off: follows exactly."));
            group.Add(Slider("Amount", settings.OperatedStrength, "How far the craft drifts. It also drifts more when zoomed in and when the camera turns faster."));
            model.AddGroup(group);
        }

        private void AddSettings(InspectorModel model)
        {
            var settings = ModSettings.Instance;
            var group = new GroupModel("Settings");
            group.Add(RatioSlider("Pad Distance", settings.Distance, "How far the camera stands from the launch pad, along the ground."));
            group.Add(Slider("Pad Bearing", settings.Bearing, "The compass direction from the launch pad to the camera. 0 is north, 90 east, 180 south, 270 west."));
            group.Add(Slider("Near", settings.NearDistance, "How far away the near positions are."));
            group.Add(Slider("Far", settings.FarDistance, "How far away the far positions are."));
            group.Add(Slider("Forward Angle", settings.ForwardAngle, "How far ahead of straight abeam Forward left and Forward right are."));
            group.Add(Slider("Aft Angle", settings.AftAngle, "How far behind straight abeam Aft left and Aft right are."));
            group.Add(Slider("Zoom Speed", settings.LeverSpeed, "How fast the zoom slider zooms when pushed all the way."));
            model.AddGroup(group);
        }

        /// <param name="arrow">Where the arrow points, clockwise from up; up is the direction of travel.</param>
        private IconButtonModel Around(string name, int arrow, Func<float> degrees) =>
            Place(name, Icons.Arrow(arrow), () => _places.StandAround(name, degrees()), () => _places.CanStandAround);

        private static IconButtonModel Place(string name, Sprite icon, Action clicked, Func<bool> enabled)
        {
            var button = Icons.Button(icon, clicked, name);
            button.UpdateAction = item => item.Enabled = enabled();
            return button;
        }

        private void OnClosed(IInspectorPanel panel)
        {
            _spot = new InspectorPanelCreationInfo.InspectorPanelRestoreState { Position = panel.Position };
            _panel = null;
            _view.ZoomLever = 0f;
            FlightButton.ShowToggled(false);
            ModSettings.SaveToDisk();
        }
    }
}
