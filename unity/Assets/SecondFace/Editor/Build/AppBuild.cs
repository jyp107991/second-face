using System;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace SecondFace.EditorTools
{
    /// <summary>
    /// The app, as CI builds it (.github/workflows/android.yml, `buildMethod`). The build action's own method first builds the
    /// Addressables content as it is committed, before <see cref="ContentBuildProcessor"/> has prepared it: a whole set of
    /// bundles that nothing uses, with a copy of the lit shader in every one. With nothing in the Library that alone took 22
    /// minutes (2026-12-23). Here the content is built once, with the player, after it is prepared.
    /// It reads the arguments the action gives its own method: where the app goes, its version, the key it is signed with.
    /// </summary>
    public static class AppBuild
    {
        public static void Android()
        {
            var args = Environment.GetCommandLineArgs();
            var path = Of(args, "customBuildPath") ?? throw new BuildFailedException("AppBuild: no -customBuildPath");
            PlayerSettings.bundleVersion = Of(args, "buildVersion") ?? PlayerSettings.bundleVersion;
            if (int.TryParse(Of(args, "androidVersionCode"), out var code)) PlayerSettings.Android.bundleVersionCode = code;
            Sign(args);
            EditorUserBuildSettings.exportAsGoogleAndroidProject = false;
            EditorUserBuildSettings.buildAppBundle = Of(args, "androidExportType") == "androidAppBundle";
            BodySlim.ImportAll();
            var options = new BuildPlayerOptions
            {
                scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray(),
                locationPathName = path,
                target = BuildTarget.Android,
                targetGroup = BuildTargetGroup.Android,
                options = args.Contains("-Development") ? BuildOptions.Development : BuildOptions.None,
            };
            Debug.Log($"AppBuild: {path}, version {PlayerSettings.bundleVersion} ({PlayerSettings.Android.bundleVersionCode}), {(EditorUserBuildSettings.buildAppBundle ? "the store's bundle" : "an app")}, {options.options}, {options.scenes.Length} scene(s)");
            var s = BuildPipeline.BuildPlayer(options).summary;
            Debug.Log($"AppBuild: {s.result}, {s.totalSize / 1048576f:0} MB, {s.totalTime.TotalSeconds:0} s, {s.totalErrors} error(s), {s.totalWarnings} warning(s)");
            EditorApplication.Exit(s.result == BuildResult.Succeeded ? 0 : 1);
        }

        /// <summary>The key: the project's own settings hold none, so an app without one here is signed with the machine's own
        /// debug key, and does not install over the last.</summary>
        private static void Sign(string[] args)
        {
            var store = Of(args, "androidKeystoreName");
            PlayerSettings.Android.useCustomKeystore = store != null;
            if (store == null) return;
            PlayerSettings.Android.keystoreName = store;
            PlayerSettings.Android.keystorePass = Of(args, "androidKeystorePass");
            PlayerSettings.Android.keyaliasName = Of(args, "androidKeyaliasName");
            PlayerSettings.Android.keyaliasPass = Of(args, "androidKeyaliasPass");
        }

        /// <summary>What stands after an argument's name; null where it is not given or stands empty.</summary>
        public static string Of(string[] args, string name)
        {
            var i = Array.IndexOf(args, "-" + name);
            return i < 0 || i + 1 >= args.Length || args[i + 1].Length == 0 || args[i + 1][0] == '-' ? null : args[i + 1];
        }
    }
}
