namespace Assets.Scripts
{
    using ModApi.Settings.Core;

    /// <summary>The mod's settings (Settings, Mods, Tracking Camera).</summary>
    public class ModSettings : SettingsCategory<ModSettings>
    {
        private static ModSettings _instance;

        public ModSettings() : base("Tracking Camera")
        {
        }

        public static ModSettings Instance => _instance ?? (_instance = Game.Instance.Settings.ModSettings.GetCategory<ModSettings>());

        /// <summary>From the pad to the camera, along the ground, in km.</summary>
        public NumericSetting<float> Distance { get; private set; }

        /// <summary>From the pad to the camera, in degrees clockwise from north.</summary>
        public NumericSetting<float> Bearing { get; private set; }

        /// <summary>A factor on the automatic framing.</summary>
        public NumericSetting<float> Zoom { get; private set; }

        protected override void InitializeSettings()
        {
            this.Distance = this.CreateNumeric<float>("Distance from Pad", 0.05f, 100f, 0.05f, "Distance")
                .SetDescription("How far the camera stands from the launch pad, along the ground.")
                .SetDisplayFormatter(x => $"{x:0.00} km")
                .SetDefault(3f);

            this.Bearing = this.CreateNumeric<float>("Bearing from Pad", 0f, 359f, 1f, "Bearing")
                .SetDescription("The compass direction from the launch pad to the camera. 0 is north, 90 east, 180 south, 270 west.")
                .SetDisplayFormatter(x => $"{x:0}°")
                .SetDefault(180f);

            this.Zoom = this.CreateNumeric<float>("Zoom", 0.25f, 8f, 0.25f, "Zoom")
                .SetDescription("On top of the automatic zoom. At 1x the craft fills about 60% of the picture's height, at 2x it is twice as large.")
                .SetDisplayFormatter(x => $"{x:0.00}x")
                .SetDefault(1f);
        }
    }
}
