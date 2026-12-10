// LR / Istanbul Sokak Yarislari - Hata gunlugu. Oyun icinde olusan istisnalari cihazda saklar
// (Android: /Android/data/<paket>/files/hata.log) ki test sirasinda hatalar raporlanabilsin.
// Kendisi asla istisna firlatmaz; dosya 256 KB'yi gecince sifirlanir.
using System;
using System.IO;
using UnityEngine;

namespace LR.Game
{
    public static class CrashLog
    {
        const long MaxBytes = 256 * 1024;
        static bool _busy, _hooked;
        static string _path;
        static string _last;
        static readonly object _lock = new object();
        static int _repeat;

        public static string FilePath { get { return _path; } }

        public static void Init()
        {
            if (_hooked) return;
            _hooked = true;
            try { _path = Path.Combine(Application.persistentDataPath, "hata.log"); } catch { _path = null; }
            Application.logMessageReceivedThreaded += OnLog;
            Write("=== Oturum " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + " · v" + Application.version
                  + " · " + SystemInfo.deviceModel + " · " + SystemInfo.operatingSystem + " · " + SystemInfo.graphicsDeviceName + " ===");
        }

        static void OnLog(string msg, string stack, LogType type)
        {
            if (type != LogType.Exception && type != LogType.Error && type != LogType.Assert) return;
            string key = msg + "|" + stack;
            if (key == _last) { if (++_repeat > 3) return; } else { _last = key; _repeat = 0; }
            Write("[" + DateTime.Now.ToString("HH:mm:ss") + "] " + type + ": " + msg + "\n" + stack);
        }

        static void Write(string line)
        {
            if (_busy || string.IsNullOrEmpty(_path)) return;
            _busy = true;
            try
            {
                lock (_lock)
                {
                    var fi = new FileInfo(_path);
                    if (fi.Exists && fi.Length > MaxBytes) File.Delete(_path);
                    File.AppendAllText(_path, line + "\n");
                }
            }
            catch { }
            finally { _busy = false; }
        }
    }
}
