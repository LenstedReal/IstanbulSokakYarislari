// LR / Istanbul Sokak Yarislari - Dokunsal geri bildirim (Android titresim; ayarlardan kapatilabilir).
using UnityEngine;

namespace LR.Game
{
    public static class Haptics
    {
        static float _last;
#if UNITY_ANDROID && !UNITY_EDITOR
        static AndroidJavaObject _vib;
        static bool _tried;
        static int _sdk;
#endif
        public static void Pulse(int ms)
        {
            if (!GameSettings.Vibrate) return;
            if (Time.unscaledTime - _last < 0.12f) return;
            _last = Time.unscaledTime;
#if UNITY_ANDROID && !UNITY_EDITOR
            // Handheld.Vibrate basvurusu sayesinde Unity VIBRATE iznini manifeste ekler (izin yoksa titresim sessizce reddedilirdi)
            if (ms <= 0) { Handheld.Vibrate(); return; }
            long len = Mathf.Clamp(ms, 5, 200);
            try
            {
                if (!_tried)
                {
                    _tried = true;
                    using (var ver = new AndroidJavaClass("android.os.Build$VERSION")) _sdk = ver.GetStatic<int>("SDK_INT");
                    using (var up = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
                    using (var act = up.GetStatic<AndroidJavaObject>("currentActivity"))
                        _vib = act.Call<AndroidJavaObject>("getSystemService", "vibrator");
                }
                if (_vib == null) return;
                if (_sdk >= 26)
                {
                    using (var fx = new AndroidJavaClass("android.os.VibrationEffect"))
                    using (var e = fx.CallStatic<AndroidJavaObject>("createOneShot", len, -1))   // -1 = DEFAULT_AMPLITUDE
                        _vib.Call("vibrate", e);
                }
                else _vib.Call("vibrate", len);
            }
            catch (System.Exception e) { Debug.LogWarning("[Haptics] " + e.Message); }
#elif UNITY_IOS && !UNITY_EDITOR
            Handheld.Vibrate();
#endif
        }
    }
}
