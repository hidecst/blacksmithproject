using UnityEngine;

namespace BlacksmithDream.Core
{
    /// <summary>
    /// Safe mobile haptic trigger for WorkPad entry feedback (3.4).
    /// Queries Android Vibrator support via JNI on Android devices; cleanly no-ops on unsupported platforms/Editor.
    /// </summary>
    public static class MobileHapticHelper
    {
        public static int TriggerAttemptCount { get; private set; }

        public static void ResetCounters()
        {
            TriggerAttemptCount = 0;
        }

        public static bool TriggerLightImpact(bool featureEnabled)
        {
            if (!featureEnabled)
                return false;

            TriggerAttemptCount++;

#if UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                using (var unityPlayer = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
                using (var activity = unityPlayer.GetStatic<AndroidJavaObject>("currentActivity"))
                {
                    if (activity == null) return false;
                    using (var vibrator = activity.Call<AndroidJavaObject>("getSystemService", "vibrator"))
                    {
                        if (vibrator == null || !vibrator.Call<bool>("hasVibrator"))
                            return false;

                        using (var version = new AndroidJavaClass("android.os.Build$VERSION"))
                        {
                            int sdkInt = version.GetStatic<int>("SDK_INT");
                            if (sdkInt >= 26)
                            {
                                using (var effectClass = new AndroidJavaClass("android.os.VibrationEffect"))
                                using (var effect = effectClass.CallStatic<AndroidJavaObject>("createOneShot", 18L, 65))
                                {
                                    vibrator.Call("vibrate", effect);
                                }
                            }
                            else
                            {
                                vibrator.Call("vibrate", 18L);
                            }
                        }
                        return true;
                    }
                }
            }
            catch
            {
                return false;
            }
#else
            return false;
#endif
        }
    }
}
