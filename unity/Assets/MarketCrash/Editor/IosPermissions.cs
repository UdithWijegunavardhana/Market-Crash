using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;

namespace MarketCrash.EditorTools
{
    /// <summary>
    /// Adds the text iOS shows when it asks to use the local network. The game needs that permission to
    /// reach a server on the same Wi-Fi. Plain text editing, so it compiles without the iOS module.
    /// </summary>
    public class IosPermissions : IPostprocessBuildWithReport
    {
        private const string Key = "NSLocalNetworkUsageDescription";
        private const string Reason = "Market Crash connects to the game server on your Wi-Fi.";

        public int callbackOrder => 0;

        public void OnPostprocessBuild(BuildReport report)
        {
            if (report.summary.platform != BuildTarget.iOS) return;

            var path = Path.Combine(report.summary.outputPath, "Info.plist");
            var plist = File.ReadAllText(path);
            if (plist.Contains(Key)) return;

            var end = plist.LastIndexOf("</dict>", System.StringComparison.Ordinal);
            if (end < 0) throw new BuildFailedException($"No <dict> in {path}");
            File.WriteAllText(path, plist.Insert(end, $"  <key>{Key}</key>\n    <string>{Reason}</string>\n  "));
        }
    }
}
