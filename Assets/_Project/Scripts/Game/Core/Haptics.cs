// LR / Istanbul Sokak Yarislari - Dokunsal geri bildirim (Android titresim; ayarlardan kapatilabilir).
using UnityEngine;

namespace LR.Game
{
    public static class Haptics
    {
        static float _last;
        public static void Pulse(int ms)
        {
            if (!GameSettings.Vibrate) return;
            if (Time.unscaledTime - _last < 0.12f) return;
            _last = Time.unscaledTime;
#if UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                using (var up = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
                using (var act = up.GetStatic<AndroidJavaObject>("currentActivity"))
                using (var vib = act.Call<AndroidJavaObject>("getSystemService", "vibrator"))
                {
                    if (vib != null) vib.Call("vibrate", (long)Mathf.Clamp(ms, 5, 200));
                }
            }
            catch (System.Exception) { }
#elif UNITY_IOS && !UNITY_EDITOR
            Handheld.Vibrate();
#endif
        }
    }
}
