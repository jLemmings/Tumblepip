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

        /// <summary>The first language in the phone's settings, such as de-CH.</summary>
        public static string Language
        {
            get
            {
                try
                {
                    // Not Locale.getDefault: Android puts a language there that
                    // it thinks the app supports, which may not be the first.
                    using var resources = new AndroidJavaClass("android.content.res.Resources");
                    using var system = resources.CallStatic<AndroidJavaObject>("getSystem");
                    using var configuration = system.Call<AndroidJavaObject>("getConfiguration");
                    using var locales = configuration.Call<AndroidJavaObject>("getLocales");
                    using var locale = locales.Call<AndroidJavaObject>("get", 0);
                    return locale.Call<string>("toLanguageTag");
                }
                catch (AndroidJavaException e)
                {
                    Debug.LogWarning($"No language: {e.Message}");
                    return "en";
                }
            }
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

        /// <summary>Lets the player choose an app to send a text with.</summary>
        public static void Share(string text)
        {
            try
            {
                using var intent = new AndroidJavaObject("android.content.Intent", "android.intent.action.SEND");
                intent.Call<AndroidJavaObject>("setType", "text/plain").Dispose();
                intent.Call<AndroidJavaObject>("putExtra", "android.intent.extra.TEXT", text).Dispose();
                using var intents = new AndroidJavaClass("android.content.Intent");
                using var chooser = intents.CallStatic<AndroidJavaObject>("createChooser", intent, null);
                using var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
                using var activity = player.GetStatic<AndroidJavaObject>("currentActivity");
                activity.Call("startActivity", chooser);
            }
            catch (AndroidJavaException e)
            {
                Debug.LogWarning($"Can't share: {e.Message}");
            }
        }
#else
        public static void Share(string text) => GUIUtility.systemCopyBuffer = text;

        public static string Language => System.Globalization.CultureInfo.CurrentUICulture.Name;

        public static void ReceiveBroadcasts(bool on)
        {
        }

        public static void Vibrate(int milliseconds, int strength)
        {
        }
#endif
    }
}
