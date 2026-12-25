namespace TrackingCamera
{
    /// <summary>Logging with the mod's prefix, to find its lines in Player.log.</summary>
    internal static class Log
    {
        private const string Prefix = "[TrackingCamera] ";

        public static void Info(string message) => UnityEngine.Debug.Log(Prefix + message);

        public static void Warning(string message) => UnityEngine.Debug.LogWarning(Prefix + message);
    }
}
