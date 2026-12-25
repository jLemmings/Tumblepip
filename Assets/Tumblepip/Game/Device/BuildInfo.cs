using System;
using UnityEngine;

namespace Tumblepip.Device
{
    /// <summary>Facts about this build, written by the build script.</summary>
    [Serializable]
    public sealed class BuildInfo
    {
        public string channel = "";
        public string branch = "";
        public string commit = "";

        /// <summary>Whether this is a test build from a branch.</summary>
        public bool IsDev => channel == "dev";

        public string Version => channel.Length == 0 ? "local build" : Application.version;

        public static BuildInfo Load()
        {
            var file = Resources.Load<TextAsset>("build-info");
            return file == null ? new BuildInfo() : JsonUtility.FromJson<BuildInfo>(file.text);
        }
    }
}
