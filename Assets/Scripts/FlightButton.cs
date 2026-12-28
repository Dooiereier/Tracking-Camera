namespace TrackingCamera
{
    using System;
    using System.Linq;
    using System.Xml.Linq;
    using Assets.Scripts;
    using Assets.Scripts.Flight.UI;
    using ModApi.Ui;
    using UI.Xml;
    using UnityEngine;

    /// <summary>The mod's button at the end of the flight button bar.</summary>
    internal static class FlightButton
    {
        private const string ButtonId = "tracking-camera-toggle";
        private const string ToggledClass = "panel-button-icon-toggled";
        private const int FramesBetweenSearches = 30;

        private static XmlElement _connected;

        public static void Register() =>
            Game.Instance.UserInterface.AddBuildUserInterfaceXmlAction(UserInterfaceIds.Flight.NavPanel, OnBuildNavPanel);

        /// <summary>
        /// Each frame in flight. The nav panel never runs a request's rebuilt action, so the button
        /// is looked up once it exists.
        /// </summary>
        public static void ConnectIfNeeded(Action clicked)
        {
            if (_connected != null || Time.frameCount % FramesBetweenSearches != 0)
            {
                return;
            }

            var controller = UnityEngine.Object.FindObjectOfType<NavPanelController>();
            var layout = controller != null ? (XmlLayout)((IXmlLayoutController)controller).XmlLayout : null;
            if (layout == null)
            {
                return;
            }

            var button = layout.GetElementById(ButtonId);
            _connected = button ?? layout.XmlElement;
            if (button == null)
            {
                Log.Warning("Couldn't find the flight button.");
                return;
            }

            button.AddOnClickEvent(() => clicked());
        }

        public static void ShowToggled(bool toggled)
        {
            if (_connected == null)
            {
                return;
            }

            if (toggled)
            {
                _connected.AddClass(ToggledClass);
            }
            else
            {
                _connected.RemoveClass(ToggledClass);
            }
        }

        private static void OnBuildNavPanel(BuildUserInterfaceXmlRequest request)
        {
            try
            {
                XNamespace ns = XmlLayoutConstants.XmlNamespace;
                var bar = request.XmlDocument.Descendants(ns + "VerticalLayout")
                    .FirstOrDefault(layout => (string)layout.Attribute("name") == "NavPanel");
                if (bar == null)
                {
                    Log.Warning("Couldn't find where to put the flight button.");
                    return;
                }

                bar.Add(new XElement(ns + "ContentButton",
                    new XAttribute("id", ButtonId),
                    new XAttribute("class", "panel-button audio-btn-click"),
                    new XAttribute("tooltip", TrackingCameraView.ViewName),
                    new XElement(ns + "Image",
                        new XAttribute("class", "panel-button-icon"),
                        new XAttribute("sprite", Icons.ViewPath))));
            }
            catch (Exception e)
            {
                Log.Warning("Couldn't add the flight button: " + e);
            }
        }
    }
}
