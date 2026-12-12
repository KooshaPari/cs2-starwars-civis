using System;
using System.Globalization;
using System.IO;
using System.Text;
using Game;
using Game.Modding;
using UnityEngine;

namespace Cs2StarWarsCivis.Bridge
{
    /// <summary>
    /// Minimal load-proof entry point. Contract recovered from the operator's own
    /// source at C:\Users\koosh\CodeProjects\War-Skylines-II\src\Wsii.P1H\Mod.cs:
    /// namespace Wsii.P1H, sealed class Mod : IMod, OnLoad(UpdateSystem), OnDispose().
    /// </summary>
    public sealed class Mod : IMod
    {
        private const string Tag = "[Cs2Bridge]";
        private const string FolderName = "Cs2StarWarsCivisBridge";
        private static readonly object Gate = new object();
        private static string _logPath;

        public void OnLoad(UpdateSystem updateSystem)
        {
            Log("OnLoad enter");
            try
            {
                Log("mod-dir " + ResolveModDirectory());
                Log("log-path " + LogPath());
            }
            catch (Exception ex)
            {
                Log("OnLoad-ERROR " + ex.GetType().Name + ": " + ex.Message);
            }

            Log("OnLoad exit");
        }

        public void OnDispose()
        {
            Log("OnDispose");
        }

        internal static string DataDirectory()
        {
            try
            {
                string persistent = Application.persistentDataPath;
                if (!string.IsNullOrEmpty(persistent))
                {
                    return persistent;
                }
            }
            catch (Exception)
            {
                // Application is unavailable outside Unity; fall through.
            }

            return Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
                "AppData", "LocalLow", "Colossal Order", "Cities Skylines II");
        }

        internal static string ResolveModDirectory()
        {
            string asmDir = null;
            try
            {
                string location = typeof(Mod).Assembly.Location;
                if (!string.IsNullOrEmpty(location))
                {
                    asmDir = Path.GetDirectoryName(location);
                }
            }
            catch (Exception)
            {
                asmDir = null;
            }

            if (!string.IsNullOrEmpty(asmDir) && File.Exists(Path.Combine(asmDir, "mod.json")))
            {
                return asmDir;
            }

            return Path.Combine(DataDirectory(), "Mods", FolderName);
        }

        internal static string LogPath()
        {
            if (_logPath == null)
            {
                _logPath = Path.Combine(ResolveModDirectory(), "bridge.log");
            }

            return _logPath;
        }

        internal static void Log(string message)
        {
            string line = DateTime.UtcNow.ToString("yyyy-MM-ddTHH:mm:ss.fffZ", CultureInfo.InvariantCulture)
                + " " + Tag + " " + message;

            lock (Gate)
            {
                try
                {
                    string path = LogPath();
                    string dir = Path.GetDirectoryName(path);
                    if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
                    {
                        Directory.CreateDirectory(dir);
                    }

                    File.AppendAllText(path, line + Environment.NewLine, Encoding.UTF8);
                }
                catch (Exception)
                {
                    // Logging must never break the mod (PLAN-v2 logger rule).
                }
            }

            Debug.Log(line);
        }
    }
}
