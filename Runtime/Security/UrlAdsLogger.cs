using System;

namespace Frogobox.UrlAds.Security
{
    /// <summary>
    /// Internal gated logger that routes to <c>UnityEngine.Debug</c> inside Unity
    /// and stays silent in headless test environments unless enabled.
    /// </summary>
    public static class UrlAdsLogger
    {
        private const string Tag = "[UrlAdsSdk] ";

        public static volatile bool Enabled;
        public static Action<string> DebugSink;
        public static Action<string, Exception> WarningSink;

        public static void Debug(string message)
        {
            if (!Enabled) return;
            Action<string> sink = DebugSink;
            if (sink != null)
            {
                sink(Tag + message);
                return;
            }
#if UNITY_5_3_OR_NEWER
            UnityEngine.Debug.Log(Tag + message);
#endif
        }

        public static void Warn(string message, Exception cause = null)
        {
            if (!Enabled) return;
            Action<string, Exception> sink = WarningSink;
            if (sink != null)
            {
                sink(Tag + message, cause);
                return;
            }
#if UNITY_5_3_OR_NEWER
            if (cause != null)
            {
                UnityEngine.Debug.LogWarning(Tag + message + " (" + cause.Message + ")");
            }
            else
            {
                UnityEngine.Debug.LogWarning(Tag + message);
            }
#endif
        }
    }
}
