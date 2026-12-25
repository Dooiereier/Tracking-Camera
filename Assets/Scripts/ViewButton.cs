namespace TrackingCamera
{
    using System.Linq;
    using System.Xml.Linq;
    using Assets.Scripts;
    using Assets.Scripts.Flight.GameView.Cameras;
    using Assets.Scripts.Flight.UI;
    using ModApi.Ui;

    /// <summary>The view's button in the game's own camera list (the view panel, top left in flight).</summary>
    internal static class ViewButton
    {
        private const string PanelId = "Ui/Xml/Flight/ViewPanel";
        private const string NeighbourId = "camera-fly-by-stationary";
        private const string ButtonId = "tracking-camera-button";
        private const string Icon = "Ui/Sprites/Common/IconSearch";

        private static bool _inLayout;

        /// <summary>Once, at the mod's start: each time the game builds the panel, the button is in its layout.</summary>
        public static void AddToViewPanel()
        {
            Game.Instance.UserInterface.AddBuildUserInterfaceXmlAction(PanelId, Build);
        }

        /// <summary>Ties the button to the view. The panel then selects the view and marks the button itself.</summary>
        public static void Connect(CameraMode mode)
        {
            var panel = UnityEngine.Object.FindObjectOfType<ViewPanelController>(true);
            if (!_inLayout || panel == null)
            {
                Log.Warning($"No button in the view panel (in the layout: {_inLayout}, panel found: {panel != null}). The view keys still reach the view.");
                return;
            }

            var button = panel.RegisterCameraButton(ButtonId, mode);
            Log.Info($"Button in the view panel: {button != null}.");
        }

        private static void Build(BuildUserInterfaceXmlRequest request)
        {
            var neighbour = request.XmlDocument.Descendants().FirstOrDefault(x => (string)x.Attribute("id") == NeighbourId);
            _inLayout = neighbour != null;
            if (!_inLayout)
            {
                return;
            }

            var button = new XElement(neighbour);
            button.SetAttributeValue("id", ButtonId);
            button.SetAttributeValue("tooltip", TrackingCameraView.ViewName);
            button.Elements().FirstOrDefault(x => x.Name.LocalName == "Image")?.SetAttributeValue("sprite", Icon);
            neighbour.AddAfterSelf(button);
        }
    }
}
