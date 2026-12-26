using System;
using SecondFace.Core.Save;
using UnityEngine;

namespace SecondFace.Game.Play
{
    /// <summary>
    /// The game's own record of what goes wrong (P13; Core <see cref="RunRecord"/>), on the device alone: warnings and faults as Unity
    /// tells them, whether the run before stopped by itself, and why the phone says it did (Android 11 on: a crash, no answer, no
    /// memory left). <see cref="Share"/> hands it to whatever the player picks; nothing is sent by itself.
    /// </summary>
    public static class Troubles
    {
        public static RunRecord Record { get; private set; }

        /// <summary>The record begins (once a run), beside the saves.</summary>
        public static void Begin(string folder)
        {
            if (Record != null) return;
            Record = new RunRecord(folder, () => DateTime.UtcNow.ToString("HH:mm:ss"));
            Record.Begin($"The Second Face {Application.version} · {SystemInfo.operatingSystem} · {SystemInfo.deviceModel} · {SystemInfo.graphicsDeviceName} ({SystemInfo.graphicsDeviceType}) · {SystemInfo.systemMemorySize} MB");
            if (Record.Stopped != null && LastExit() is string why) Record.Say("warning", "the phone says of the run before: " + why);
            Application.logMessageReceivedThreaded += Heard;
        }

        public static void End()
        {
            Application.logMessageReceivedThreaded -= Heard;
            Record = null;
        }

        private static void Heard(string message, string trace, LogType type)
        {
            if (type == LogType.Log) return;
            Record?.Say(type == LogType.Warning ? "warning" : "fault", message, type == LogType.Warning ? null : trace);
        }

        /// <summary>Hands the report over: Android's own sheet of where to send words; elsewhere onto the clipboard.</summary>
        public static void Share()
        {
            var text = Record?.Report();
            if (string.IsNullOrEmpty(text)) return;
            if (text.Length > 90_000) text = text.Substring(0, 45_000) + "\n...\n" + text.Substring(text.Length - 45_000);
#if UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                using var intentClass = new AndroidJavaClass("android.content.Intent");
                using var intent = new AndroidJavaObject("android.content.Intent", intentClass.GetStatic<string>("ACTION_SEND"));
                intent.Call<AndroidJavaObject>("setType", "text/plain")?.Dispose();
                intent.Call<AndroidJavaObject>("putExtra", intentClass.GetStatic<string>("EXTRA_TEXT"), text)?.Dispose();
                using var chooser = intentClass.CallStatic<AndroidJavaObject>("createChooser", intent, UI.Strings.Get("title.share"));
                using var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
                using var activity = player.GetStatic<AndroidJavaObject>("currentActivity");
                activity.Call("startActivity", chooser);
                return;
            }
            catch (Exception e) { Debug.LogWarning($"Troubles: not shared ({e.Message}); on the clipboard"); }
#endif
            GUIUtility.systemCopyBuffer = text;
        }

        /// <summary>Why the phone says the last run ended (null where it does not say).</summary>
        private static string LastExit()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                using var build = new AndroidJavaClass("android.os.Build$VERSION");
                if (build.GetStatic<int>("SDK_INT") < 30) return null;
                using var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
                using var activity = player.GetStatic<AndroidJavaObject>("currentActivity");
                using var manager = activity.Call<AndroidJavaObject>("getSystemService", "activity");
                using var list = manager.Call<AndroidJavaObject>("getHistoricalProcessExitReasons", null, 0, 1);
                if (list.Call<int>("size") == 0) return null;
                using var info = list.Call<AndroidJavaObject>("get", 0);
                var reason = info.Call<int>("getReason");
                var name = reason switch { 2 => "ended by a signal", 3 => "no memory left", 4 => "a crash", 5 => "a crash in native code", 6 => "it stopped answering", 10 => "closed by the player", _ => "reason " + reason };
                return $"{name} ({info.Call<string>("getDescription")})";
            }
            catch (Exception) { return null; }
#else
            return null;
#endif
        }
    }
}
