using System.IO;
using System.Linq;
using System.Xml;
using UnityEditor.Android;
using UnityEngine;

namespace SecondFace.EditorTools
{
    /// <summary>
    /// After any press that is not a touch (a keyboard's key, a pad's button, the Back button of some phones) Android lays its own
    /// mark over whatever has the keys: here that is the whole game, tinted in the phone's accent colour with a border round the
    /// screen (seen on the emulated phone once a name had been typed). The game shows what is chosen itself, so its theme does without.
    /// </summary>
    public sealed class AppTheme : IPostGenerateGradleAndroidProject
    {
        public const string Item = "android:defaultFocusHighlightEnabled";

        public int callbackOrder => 1001;

        public void OnPostGenerateGradleAndroidProject(string path)
        {
            var changed = 0;
            foreach (var root in new[] { Path.Combine(path, "src/main/res"), Path.Combine(path, "../launcher/src/main/res") })
            {
                if (!Directory.Exists(root)) continue;
                foreach (var file in Directory.GetFiles(root, "*.xml", SearchOption.AllDirectories).Where(f => Path.GetFileName(Path.GetDirectoryName(f)).StartsWith("values")))
                {
                    var was = File.ReadAllText(file);
                    var now = Plain(was);
                    if (now == was) continue;
                    File.WriteAllText(file, now);
                    changed++;
                }
            }
            if (changed == 0) Debug.LogWarning("AppTheme: no theme of Unity's found; Android may tint the screen after a key");
            else Debug.Log($"AppTheme: no mark of Android's over the game ({changed} files)");
        }

        /// <summary>A file of styles in which every theme of Unity's does without the mark (the same text where it has none).</summary>
        public static string Plain(string styles)
        {
            if (!styles.Contains("UnityTheme")) return styles;
            var doc = new XmlDocument { PreserveWhitespace = true };
            doc.LoadXml(styles);
            var any = false;
            foreach (var style in doc.DocumentElement.ChildNodes.OfType<XmlElement>().Where(e => e.Name == "style" && e.GetAttribute("name").Contains("UnityTheme")))
            {
                if (style.ChildNodes.OfType<XmlElement>().Any(e => e.GetAttribute("name") == Item)) continue;
                var item = doc.CreateElement("item");
                item.SetAttribute("name", Item);
                item.InnerText = "false";
                style.AppendChild(item);
                any = true;
            }
            return any ? doc.OuterXml : styles;
        }
    }
}
