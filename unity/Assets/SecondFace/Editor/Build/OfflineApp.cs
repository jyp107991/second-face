using System.IO;
using System.Linq;
using System.Xml;
using UnityEditor;
using UnityEditor.Android;
using UnityEngine;

namespace SecondFace.EditorTools
{
    /// <summary>
    /// The app never goes on the network (P13), and the phone holds it to that: Unity asks for the internet wherever its web requests
    /// are used, and ours read only files inside the app (the content and the world, which Android keeps in the package). So the
    /// release asks for no network permission at all, and the store's privacy answers (docs/STORE.md) are facts of the package. A
    /// development build keeps them, for the profiler.
    /// </summary>
    public sealed class OfflineApp : IPostGenerateGradleAndroidProject
    {
        public static readonly string[] Network = { "android.permission.INTERNET", "android.permission.ACCESS_NETWORK_STATE", "android.permission.ACCESS_WIFI_STATE" };
        private const string Android = "http://schemas.android.com/apk/res/android", Tools = "http://schemas.android.com/tools";

        public int callbackOrder => 1000;

        public void OnPostGenerateGradleAndroidProject(string path)
        {
            if (EditorUserBuildSettings.development) return;
            // (the library's manifest is where Unity writes them; the launcher's has the last word when they are merged, so that no
            // package's own library brings them back)
            foreach (var (file, forbid) in new[] { (Path.Combine(path, "src/main/AndroidManifest.xml"), false), (Path.Combine(path, "../launcher/src/main/AndroidManifest.xml"), true) })
            {
                if (!File.Exists(file)) { Debug.LogWarning($"OfflineApp: no {file}"); continue; }
                File.WriteAllText(file, Without(File.ReadAllText(file), forbid));
            }
            Debug.Log("OfflineApp: the app asks for no network permission");
        }

        /// <summary>A manifest that asks for no network permission; with <paramref name="forbid"/>, one that also takes them out of
        /// every manifest merged under it.</summary>
        public static string Without(string manifest, bool forbid)
        {
            var doc = new XmlDocument { PreserveWhitespace = true };
            doc.LoadXml(manifest);
            var root = doc.DocumentElement;
            foreach (var e in root.ChildNodes.OfType<XmlElement>().Where(e => e.Name.StartsWith("uses-permission") && Network.Contains(e.GetAttribute("name", Android))).ToList()) root.RemoveChild(e);
            if (forbid)
            {
                root.SetAttribute("xmlns:tools", Tools);
                foreach (var name in Network)
                {
                    var e = doc.CreateElement("uses-permission");
                    e.SetAttribute("name", Android, name);
                    e.SetAttribute("node", Tools, "remove");
                    root.PrependChild(e);
                }
            }
            return doc.OuterXml;
        }
    }
}
