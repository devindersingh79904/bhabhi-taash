using UnityEngine;

namespace Bhabhi.UI
{
    internal static class OnScreenKeyboard
    {
        /// <summary>Pixels covered at the bottom of the screen, or 0 while the keyboard is closed.</summary>
        public static float Height()
        {
            if (!TouchScreenKeyboard.visible) return 0;
            float height = TouchScreenKeyboard.area.height;
#if UNITY_ANDROID && !UNITY_EDITOR
            // Unity reports no area below Android 11.
            if (height <= 0) height = HiddenPartOfWindow();
#endif
            return height;
        }

#if UNITY_ANDROID && !UNITY_EDITOR
        private static float HiddenPartOfWindow()
        {
            using var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
            using var activity = player.GetStatic<AndroidJavaObject>("currentActivity");
            using var window = activity.Call<AndroidJavaObject>("getWindow");
            using var view = window.Call<AndroidJavaObject>("getDecorView");
            using var visible = new AndroidJavaObject("android.graphics.Rect");
            view.Call("getWindowVisibleDisplayFrame", visible);
            return Mathf.Max(0, view.Call<int>("getHeight") - visible.Get<int>("bottom"));
        }
#endif
    }
}
