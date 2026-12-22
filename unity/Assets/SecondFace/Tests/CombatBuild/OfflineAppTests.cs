using NUnit.Framework;
using SecondFace.EditorTools;

namespace SecondFace.Tests
{
    /// <summary>The release asks for no network permission (docs/STORE.md says so to the store and the player).</summary>
    public class OfflineAppTests
    {
        private const string Manifest = "<?xml version=\"1.0\" encoding=\"utf-8\"?>\n<manifest xmlns:android=\"http://schemas.android.com/apk/res/android\">\n"
            + "  <uses-permission android:name=\"android.permission.INTERNET\" />\n  <uses-permission android:name=\"android.permission.VIBRATE\" />\n  <application android:label=\"x\" />\n</manifest>";

        [Test]
        public void TheReleaseAsksForNoNetwork()
        {
            var library = OfflineApp.Without(Manifest, false);
            Assert.That(library, Does.Not.Contain("INTERNET"));
            Assert.That(library, Does.Contain("VIBRATE").And.Contain("android:label=\"x\""));
            var launcher = OfflineApp.Without(Manifest, true);
            foreach (var p in OfflineApp.Network) Assert.That(launcher, Does.Contain($"android:name=\"{p}\"").And.Contain("tools:node=\"remove\""));
            Assert.That(launcher.Split(new[] { "INTERNET" }, System.StringSplitOptions.None).Length, Is.EqualTo(2), "once, to be taken out");
            Assert.That(OfflineApp.Without(launcher, true).Split(new[] { "INTERNET" }, System.StringSplitOptions.None).Length, Is.EqualTo(2), "a second time changes nothing");
        }
    }
}
