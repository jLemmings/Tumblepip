using UnityEngine;

namespace Tumblepip.Device
{
    /// <summary>Android features that Unity has no API for. Does nothing elsewhere.</summary>
    public static class Phone
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        private static AndroidJavaObject _lock;
        private static AndroidJavaObject _vibrator;

        private static AndroidJavaObject Service(string name)
        {
            using var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
            using var activity = player.GetStatic<AndroidJavaObject>("currentActivity");
            using var context = activity.Call<AndroidJavaObject>("getApplicationContext");
            return context.Call<AndroidJavaObject>("getSystemService", name);
        }

        /// <summary>Phones ignore broadcasts from the network unless an app asks for them.</summary>
        public static void ReceiveBroadcasts(bool on)
        {
            try
            {
                if (_lock == null)
                {
                    using var wifi = Service("wifi");
                    _lock = wifi.Call<AndroidJavaObject>("createMulticastLock", "tumblepip");
                    _lock.Call("setReferenceCounted", false);
                }
                _lock.Call(on ? "acquire" : "release");
            }
            catch (AndroidJavaException e)
            {
                // Joining by address still works.
                Debug.LogWarning($"No multicast lock: {e.Message}");
            }
        }

        public static void Vibrate(int milliseconds, int strength)
        {
            try
            {
                _vibrator ??= Service("vibrator");
                using var effects = new AndroidJavaClass("android.os.VibrationEffect");
                using var effect = effects.CallStatic<AndroidJavaObject>(
                    "createOneShot", (long)milliseconds, strength);
                _vibrator.Call("vibrate", effect);
            }
            catch (AndroidJavaException e)
            {
                Debug.LogWarning($"Can't vibrate: {e.Message}");
            }
        }
#else
        public static void ReceiveBroadcasts(bool on)
        {
        }

        public static void Vibrate(int milliseconds, int strength)
        {
        }
#endif
    }
}
