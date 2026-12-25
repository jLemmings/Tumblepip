using System;
using System.IO;
using System.Xml;
using Tumblepip.Device;
using UnityEditor;
using UnityEditor.Android;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Tumblepip.Editor
{
    /// <summary>
    /// Builds the Android app from the command line:
    /// <c>-executeMethod Tumblepip.Editor.Build.Android -output build/app.apk</c>.
    /// </summary>
    /// <remarks>
    /// Optional: <c>-channel dev|release|ci -appVersion 1.2.3 -versionCode 5
    /// -branch name -commit sha</c>. An output that ends in .aab gives
    /// a bundle for Google Play. CI signs the result afterwards, so that the keys
    /// never reach Unity.
    /// </remarks>
    public static class Build
    {
        private const string InfoPath = "Assets/Tumblepip/Resources/build-info.json";

        public static void Android()
        {
            var output = Argument("output") ?? "build/tumblepip.apk";
            var channel = Argument("channel") ?? "";
            var isDev = channel == "dev";
            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(output)));

            // These belong to this build, not to the project.
            var version = PlayerSettings.bundleVersion;
            var code = PlayerSettings.Android.bundleVersionCode;
            try
            {
                PlayerSettings.bundleVersion = Argument("appVersion") ?? File.ReadAllText("version.txt").Trim();
                PlayerSettings.Android.bundleVersionCode = int.Parse(Argument("versionCode") ?? "1");
                if (isDev)
                {
                    // Installs next to the released app instead of replacing it.
                    PlayerSettings.productName = "Tumblepip Dev";
                    PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, ProjectSetup.AppId + ".dev");
                }
                PlayerSettings.Android.useCustomKeystore = false;
                EditorUserBuildSettings.buildAppBundle = output.EndsWith(".aab");

                File.WriteAllText(InfoPath, JsonUtility.ToJson(new BuildInfo
                {
                    channel = channel,
                    branch = Argument("branch") ?? "",
                    commit = Argument("commit") ?? "",
                }));
                AssetDatabase.ImportAsset(InfoPath);

                var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
                {
                    scenes = new[] { ProjectSetup.ScenePath },
                    locationPathName = output,
                    target = BuildTarget.Android,
                    targetGroup = BuildTargetGroup.Android,
                    options = BuildOptions.StrictMode,
                });
                if (report.summary.result != BuildResult.Succeeded)
                    throw new BuildFailedException($"The build failed with {report.summary.totalErrors} errors.");
                Debug.Log($"Built {output}, {new FileInfo(output).Length / 1024 / 1024} MB.");
            }
            finally
            {
                PlayerSettings.bundleVersion = version;
                PlayerSettings.Android.bundleVersionCode = code;
                PlayerSettings.productName = "Tumblepip";
                PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, ProjectSetup.AppId);
                AssetDatabase.DeleteAsset(InfoPath);
                AssetDatabase.SaveAssets();
            }
        }

        private static string Argument(string name)
        {
            var all = Environment.GetCommandLineArgs();
            var i = Array.IndexOf(all, "-" + name);
            return i >= 0 && i + 1 < all.Length ? all[i + 1] : null;
        }
    }

    /// <summary>Adds the permissions that Unity can't work out by itself.</summary>
    internal sealed class Permissions : IPostGenerateGradleAndroidProject
    {
        private const string Android = "http://schemas.android.com/apk/res/android";

        public int callbackOrder => 0;

        public void OnPostGenerateGradleAndroidProject(string path)
        {
            var file = Path.Combine(path, "src/main/AndroidManifest.xml");
            var manifest = new XmlDocument();
            manifest.Load(file);
            foreach (var name in new[] { "CHANGE_WIFI_MULTICAST_STATE", "VIBRATE" })
            {
                var permission = manifest.CreateElement("uses-permission");
                permission.SetAttribute("name", Android, "android.permission." + name);
                manifest.DocumentElement.AppendChild(permission);
            }
            manifest.Save(file);
        }
    }
}
