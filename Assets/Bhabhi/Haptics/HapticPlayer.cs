using UnityEngine;

namespace Bhabhi.Haptics
{
    /// <summary>Short vibrations on Android; silent where the device has none or the user has turned them off.</summary>
    public sealed class HapticPlayer
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        private readonly AndroidJavaObject _vibrator;

        public HapticPlayer()
        {
            try
            {
                using var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
                using var activity = player.GetStatic<AndroidJavaObject>("currentActivity");
                var vibrator = activity.Call<AndroidJavaObject>("getSystemService", "vibrator");
                if (vibrator != null && vibrator.Call<bool>("hasVibrator")) _vibrator = vibrator;
            }
            catch (AndroidJavaException)
            {
                _vibrator = null;
            }
        }
#endif

        public bool Enabled { get; set; } = true;

        /// <summary>Vibrations requested while switched on, whether or not the device has a motor.</summary>
        public int Count { get; private set; }

        public void Tick() => Vibrate(15);

        /// <summary>Your turn: clearly stronger than touching a card.</summary>
        public void Nudge() => Vibrate(40);

        public void Thud() => Vibrate(60);

        private void Vibrate(long milliseconds)
        {
            if (!Enabled) return;
            Count++;
#if UNITY_ANDROID && !UNITY_EDITOR
            if (_vibrator == null) return;
            try
            {
                const int defaultAmplitude = -1;
                using var effects = new AndroidJavaClass("android.os.VibrationEffect");
                using var effect = effects.CallStatic<AndroidJavaObject>("createOneShot", milliseconds, defaultAmplitude);
                _vibrator.Call("vibrate", effect);
            }
            catch (AndroidJavaException e)
            {
                // Referencing Handheld.Vibrate also makes Unity add the VIBRATE permission to the manifest.
                Handheld.Vibrate();
                Enabled = false;
                Debug.LogWarning("vibration unavailable: " + e.GetType().Name);
            }
#endif
        }
    }
}
