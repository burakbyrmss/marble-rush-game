using System.Collections.Generic;
using System.IO;
using System.Linq;
using MarbleRush.Core.Configuration;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace MarbleRush.Editor
{
    /// <summary>
    /// Menu: Marble Rush > Build Windows Release. Applies the window settings, checks that the shipped GameSettings
    /// match the spec defaults (requirements §1, §3, §8, §10), then builds the Windows player into Builds/Windows/.
    /// </summary>
    public static class ReleaseBuild
    {
        const string OutputFolder = "Builds/Windows";
        const string ExecutableName = "Marble Rush.exe";

        [MenuItem("Marble Rush/Build Windows Release")]
        public static void Build()
        {
            ProjectSetup.ApplyPlayerSettings();

            List<string> problems = CheckSettings();
            if (problems.Count > 0 && !EditorUtility.DisplayDialog("GameSettings differ from the spec",
                    "The shipped first-run defaults are not the spec values:\n\n• " + string.Join("\n• ", problems) +
                    "\n\nBuild anyway?", "Build anyway", "Cancel"))
                return;

            string[] scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
            if (scenes.Length == 0)
            {
                EditorUtility.DisplayDialog("No scenes", "Add Assets/_Game/Scenes/Main.unity to File > Build Profiles first.", "OK");
                return;
            }

            string output = Path.Combine(OutputFolder, ExecutableName);
            BuildReport report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = scenes,
                locationPathName = output,
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.None,
            });

            if (report.summary.result == BuildResult.Succeeded)
            {
                Debug.Log($"[Marble Rush] Release built: {Path.GetFullPath(output)} ({report.summary.totalSize / (1024 * 1024)} MB)");
                EditorUtility.RevealInFinder(output);
            }
            else
            {
                Debug.LogError($"[Marble Rush] Release build {report.summary.result}: {report.summary.totalErrors} error(s). See the Console.");
            }
        }

        /// <summary>Differences between every GameSettings asset in the project and the spec's first-run defaults.</summary>
        static List<string> CheckSettings()
        {
            var problems = new List<string>();
            string[] guids = AssetDatabase.FindAssets("t:" + nameof(GameSettings));
            if (guids.Length == 0)
                problems.Add("No GameSettings asset found; the game will run on code defaults.");

            foreach (string guid in guids)
            {
                var settings = AssetDatabase.LoadAssetAtPath<GameSettings>(AssetDatabase.GUIDToAssetPath(guid));
                void Expect(bool ok, string message)
                {
                    if (!ok) problems.Add(message);
                }

                Expect(settings.LobbySeconds == 60f, $"Lobby is {settings.LobbySeconds} s (spec: 60)");
                Expect(settings.CountdownSeconds == 5f, $"Countdown is {settings.CountdownSeconds} s (spec: 5)");
                Expect(settings.RaceTimeLimitSeconds == 90f, $"Race time limit is {settings.RaceTimeLimitSeconds} s (spec: 90)");
                Expect(settings.ResultsSeconds == 12f, $"Results is {settings.ResultsSeconds} s (spec: 12)");
                Expect(settings.PlayerCap == 30, $"Player Cap is {settings.PlayerCap} (spec: 30)");
                Expect(!settings.GiftJoin, "Gift Join is on (spec: off by default)");
                Expect(settings.EventSource == EventSourceKind.TikFinity, "First-run Event Source is the Simulator (release: TikFinity)");
                Expect(!settings.CaptureTikFinityMessages, "TikFinity message capture is on (it records viewer names; release: off)");
            }
            return problems;
        }
    }
}
