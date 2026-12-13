using UnityEngine;

namespace PickaxeFall
{
    internal static class Haptics
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        static float nextPulse;
#endif
        public static void Pulse(GameSettings settings, bool strong = false)
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            if (!settings.Vibration || Time.unscaledTime < nextPulse) return;
            nextPulse = Time.unscaledTime + .32f;
            // System feedback respects the phone's touch feedback preference.
            try
            {
                using var unity = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
                using var activity = unity.GetStatic<AndroidJavaObject>("currentActivity");
                activity?.Call("runOnUiThread", new AndroidJavaRunnable(() =>
                {
                    try
                    {
                        using var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
                        using var host = player.GetStatic<AndroidJavaObject>("currentActivity");
                        using var window = host?.Call<AndroidJavaObject>("getWindow");
                        using var view = window?.Call<AndroidJavaObject>("getDecorView");
                        view?.Call<bool>("performHapticFeedback", strong ? 0 : 1);
                    }
                    catch (AndroidJavaException e) { Debug.LogWarning(e.Message); }
                }));
            }
            catch (AndroidJavaException e) { Debug.LogWarning(e.Message); }
#endif
        }
    }
}
