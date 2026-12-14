// Copyright 2026 RealMirror contributors
// Licensed under the Apache License, Version 2.0 (the "License");
// you may not use this file except in compliance with the License.
// You may obtain a copy of the License at
//
//     http://www.apache.org/licenses/LICENSE-2.0
//
// Unless required by applicable law or agreed to in writing, software
// distributed under the License is distributed on an "AS IS" BASIS,
// WITHOUT WARRANTIES OR CONDITIONS OF ANY KIND, either express or implied.
// See the License for the specific language governing permissions and
// limitations under the License.

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

public static class RealMirrorBuild
{
    private const string PicoProjectSettingsPath = "Assets/Resources/PXR_ProjectSetting.asset";

    private static void ConfigurePicoHandTracking()
    {
        Unity.XR.PXR.PXR_ProjectSetting projectConfig =
            AssetDatabase.LoadAssetAtPath<Unity.XR.PXR.PXR_ProjectSetting>(PicoProjectSettingsPath);
        if (projectConfig == null)
        {
            throw new InvalidOperationException($"PICO project settings not found: {PicoProjectSettingsPath}");
        }

        // A source-only first import can recreate this settings object with
        // hand tracking disabled. Restore the checked-in application's actual
        // configuration before PICO's manifest preprocessor runs.
        projectConfig.handTracking = true;
        projectConfig.enableRecommendMSAA = true;
        projectConfig.recommendMSAA = true;
        projectConfig.portalInited = true;
        EditorUtility.SetDirty(projectConfig);

        List<UnityEngine.Object> preloadedAssets = PlayerSettings.GetPreloadedAssets().ToList();
        foreach (string path in new[]
                 {
                     "Assets/XR/Settings/PXR_Settings.asset",
                     "Assets/XR/XRGeneralSettingsPerBuildTarget.asset",
                 })
        {
            UnityEngine.Object asset = AssetDatabase.LoadAssetAtPath<UnityEngine.Object>(path);
            if (asset == null)
            {
                throw new InvalidOperationException($"Required XR settings not found: {path}");
            }
            if (!preloadedAssets.Contains(asset))
            {
                preloadedAssets.Add(asset);
            }
        }
        PlayerSettings.SetPreloadedAssets(preloadedAssets.ToArray());
        AssetDatabase.SaveAssets();
    }

    /// <summary>Builds the enabled scene as an ARM64 IL2CPP Android APK.</summary>
    public static void BuildAndroid()
    {
        try
        {
            string[] scenes = EditorBuildSettings.scenes
                .Where(scene => scene.enabled)
                .Select(scene => scene.path)
                .ToArray();
            if (scenes.Length == 0)
            {
                throw new InvalidOperationException("No enabled scenes in Editor Build Settings.");
            }

            string outputPath = Environment.GetEnvironmentVariable("REALMIRROR_APK_OUTPUT");
            if (string.IsNullOrEmpty(outputPath))
            {
                outputPath = Path.GetFullPath(Path.Combine(
                    Application.dataPath, "../../build/realmirror_hand_tracking_debug.apk"));
            }
            Directory.CreateDirectory(Path.GetDirectoryName(outputPath));
            ConfigurePicoHandTracking();

            // Do not require the original author's private signing key for a
            // reproducibility build. Unity signs the APK with its debug key.
            PlayerSettings.Android.useCustomKeystore = false;
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;

            BuildPlayerOptions options = new BuildPlayerOptions
            {
                scenes = scenes,
                locationPathName = outputPath,
                target = BuildTarget.Android,
                options = BuildOptions.None,
            };
            BuildReport report = BuildPipeline.BuildPlayer(options);
            // BuildPlayer can rewrite the preloaded-assets list. Restore the
            // checked-in XR settings after the report has been produced.
            ConfigurePicoHandTracking();
            BuildSummary summary = report.summary;
            Debug.Log($"RealMirror Android build: {summary.result}; output={outputPath}; size={summary.totalSize}");

            EditorApplication.Exit(summary.result == BuildResult.Succeeded ? 0 : 1);
        }
        catch (Exception exception)
        {
            Debug.LogException(exception);
            EditorApplication.Exit(1);
        }
    }
}
