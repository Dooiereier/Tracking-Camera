namespace Assets.Scripts
{
    using TrackingCamera;

    public class Mod : ModApi.Mods.GameMod
    {
        private Mod() : base()
        {
        }

        public static Mod Instance { get; } = GetModInstance<Mod>();

        // Only the view changes, never a craft.
        public override bool IsModRequiredForCraft(ModApi.Craft.CraftData craftData) => false;

        protected override void OnModInitialized()
        {
            // Registers the settings category, so that the game stores them.
            _ = ModSettings.Instance;
            ViewButton.AddToViewPanel();
            FlightButton.Register();
            Game.Instance.SceneManager.SceneLoaded += (sender, e) => TrackingCameraHost.CreateIfInFlight();
            Log.Info("Started: prototype.");
        }
    }
}
