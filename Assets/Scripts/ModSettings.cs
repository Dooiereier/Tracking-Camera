namespace Assets.Scripts
{
    using ModApi.Settings.Core;
    using TrackingCamera;

    /// <summary>
    /// The mod's settings, all in the mod's own panel in flight. The game's settings menu shows only those of
    /// the launch pad's place.
    /// </summary>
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

        /// <summary>Whether the places around the craft are the far ones.</summary>
        public BoolSetting Far { get; private set; }

        public NumericSetting<float> NearDistance { get; private set; }

        public NumericSetting<float> FarDistance { get; private set; }

        /// <summary>How far forward of straight abeam the forward diagonal places are, in degrees.</summary>
        public NumericSetting<float> ForwardAngle { get; private set; }

        /// <summary>How far aft of straight abeam the aft diagonal places are, in degrees.</summary>
        public NumericSetting<float> AftAngle { get; private set; }

        /// <summary>With the zoom slider pushed all the way: how often the zoom doubles or halves per second.</summary>
        public NumericSetting<float> LeverSpeed { get; private set; }

        /// <summary>Whether the camera follows like one operated by hand, with small errors.</summary>
        public BoolSetting Operated { get; private set; }

        /// <summary>How large those errors are; 1 is normal.</summary>
        public NumericSetting<float> OperatedStrength { get; private set; }

        /// <summary>Whether the panel in flight shows only the zoom slider and the focus arrows.</summary>
        public BoolSetting Compact { get; private set; }

        /// <summary>The game writes settings only when its own settings menu closes.</summary>
        public static void SaveToDisk()
        {
            try
            {
                Game.Instance.Settings.ModSettings.SaveSettings();
            }
            catch (System.Exception e)
            {
                Log.Warning("Couldn't save the settings: " + e.Message);
            }
        }

        protected override void InitializeSettings()
        {
            this.Distance = this.CreateNumeric<float>("Distance from Pad", 0.05f, 100f, 0.01f, "Distance")
                .SetDisplayFormatter(x => $"{x:0.00} km")
                .SetDefault(3f);

            this.Bearing = this.CreateNumeric<float>("Bearing from Pad", 0f, 359f, 1f, "Bearing")
                .SetDisplayFormatter(x => $"{x:0}°")
                .SetDefault(180f);

            this.Far = this.CreateBool("Far", "Far")
                .SetDefault(false)
                .SetState(SettingState.Hidden);

            this.NearDistance = this.CreateNumeric<float>("Near Distance", 1f, 50f, 1f, "NearDistance")
                .SetDisplayFormatter(x => $"{x:0} km")
                .SetDefault(10f)
                .SetState(SettingState.Hidden);

            // The saved name carries the default: a value saved under another default doesn't replace this one.
            this.FarDistance = this.CreateNumeric<float>("Far Distance", 10f, 500f, 5f, "FarDistance300")
                .SetDisplayFormatter(x => $"{x:0} km")
                .SetDefault(300f)
                .SetState(SettingState.Hidden);

            this.ForwardAngle = this.CreateNumeric<float>("Forward Angle", 5f, 85f, 5f, "ForwardAngle")
                .SetDisplayFormatter(x => $"{x:0}°")
                .SetDefault(65f)
                .SetState(SettingState.Hidden);

            this.AftAngle = this.CreateNumeric<float>("Aft Angle", 5f, 85f, 5f, "AftAngle")
                .SetDisplayFormatter(x => $"{x:0}°")
                .SetDefault(55f)
                .SetState(SettingState.Hidden);

            this.Operated = this.CreateBool("Camera Drift", "Operated")
                .SetDefault(false)
                .SetState(SettingState.Hidden);

            this.OperatedStrength = this.CreateNumeric<float>("Camera Drift Amount", 0f, 2f, 0.05f, "OperatedDrift")
                .SetDisplayFormatter(x => $"{x * 100f:0}%")
                .SetDefault(1f)
                .SetState(SettingState.Hidden);

            this.Compact = this.CreateBool("Compact Panel", "Compact")
                .SetDefault(false)
                .SetState(SettingState.Hidden);

            this.LeverSpeed = this.CreateNumeric<float>("Lever Speed", 0.25f, 4f, 0.25f, "LeverSpeed")
                .SetDisplayFormatter(x => $"{x:0.##}x per s")
                .SetDefault(1.5f)
                .SetState(SettingState.Hidden);
        }
    }
}
