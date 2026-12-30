using System.IO;
using System.Net;
using System.Net.Sockets;
using MarketCrash.Net;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace MarketCrash.EditorTools
{
    /// <summary>
    /// Puts this computer's Wi-Fi address into iOS development builds, so the phone finds the server without
    /// typing. It goes into the Xcode project only, never into the Unity project.
    /// </summary>
    public class IosServerAddress : IPostprocessBuildWithReport
    {
        private const int ServerPort = 3000;

        public int callbackOrder => 0;

        public void OnPostprocessBuild(BuildReport report)
        {
            var summary = report.summary;
            if (summary.platform != BuildTarget.iOS || !summary.options.HasFlag(BuildOptions.Development)) return;

            var folder = Path.Combine(summary.outputPath, "Data", "Raw");
            Directory.CreateDirectory(folder);
            var address = $"http://{LocalAddress()}:{ServerPort}";
            File.WriteAllText(Path.Combine(folder, PartyClient.BuiltInAddressFile), address);
            Debug.Log($"[IosServerAddress] The app will use {address}");
        }

        /// <summary>The address this computer uses to reach the network. Connecting a UDP socket sends nothing.</summary>
        private static IPAddress LocalAddress()
        {
            using var socket = new Socket(AddressFamily.InterNetwork, SocketType.Dgram, ProtocolType.Udp);
            socket.Connect("192.0.2.1", 9);
            return ((IPEndPoint)socket.LocalEndPoint).Address;
        }
    }
}
