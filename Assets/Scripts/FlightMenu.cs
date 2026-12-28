namespace TrackingCamera
{
    using Assets.Scripts;
    using UnityEngine;

    /// <summary>Ties the flight button and the panel to the view.</summary>
    internal sealed class FlightMenu
    {
        private readonly TrackingCameraView _view;
        private readonly FlightPanel _panel;

        public FlightMenu(TrackingCameraView view, Places places)
        {
            _view = view;
            _panel = new FlightPanel(view, places);
        }

        /// <summary>Each frame, also while paused.</summary>
        public void Update()
        {
            FlightButton.ConnectIfNeeded(_panel.Toggle);
            _panel.Update();

            // Hidden or out of focus while the zoom slider is held: letting go may never be reported.
            if (!Game.Instance.FlightScene.FlightSceneUI.Visible || !Application.isFocused)
            {
                _view.ZoomLever = 0f;
            }
        }
    }
}
