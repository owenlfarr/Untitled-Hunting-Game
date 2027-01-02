using System;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.Build.Reporting;
using UnityEditor.XR.Management;
using UnityEditor.XR.Management.Metadata;
using UnityEditor.XR.OpenXR.Features;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.XR.Management;
using UnityEngine.XR.OpenXR;
using UnityEngine.XR.OpenXR.Features.Interactions;
using UnityEngine.XR.OpenXR.Features.MetaQuestSupport;
namespace Ridge.Editor
{
    [InitializeOnLoad]
    public static class RidgeBuild
    {
        public const string Scene = "Assets/Scenes/HushRidge.unity";
        static RidgeBuild()
        {
            EditorApplication.delayCall += () =>
            {
                if (EditorApplication.isPlayingOrWillChangePlaymode || Application.isBatchMode)
                    return;
                var active = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
                if (!active.isDirty && string.IsNullOrEmpty(active.path) && !SessionState.GetBool("RidgeOpened", false))
                {
                    SessionState.SetBool("RidgeOpened", true);
                    EditorSceneManager.OpenScene(Scene);
                }
            };
        }
        [MenuItem("Untitled Hunting Game/Open expedition")]
        public static void Open()
        {
            if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                EditorSceneManager.OpenScene(Scene);
        }
        [MenuItem("Untitled Hunting Game/Configure OpenXR for Quest and PCVR")]
        public static void ConfigureVR()
        {
            if (!EditorBuildSettings.TryGetConfigObject(XRGeneralSettings.k_SettingsKey, out XRGeneralSettingsPerBuildTarget general) || general == null)
            {
                general = ScriptableObject.CreateInstance<XRGeneralSettingsPerBuildTarget>();
                AssetDatabase.CreateAsset(general, AssetDatabase.GenerateUniqueAssetPath("Assets/RidgeXR.asset"));
                EditorBuildSettings.AddConfigObject(XRGeneralSettings.k_SettingsKey, general, true);
            }
            foreach (var group in new[] { BuildTargetGroup.Standalone, BuildTargetGroup.Android })
            {
                if (!general.HasManagerSettingsForBuildTarget(group))
                    general.CreateDefaultManagerSettingsForBuildTarget(group);
                var manager = general.ManagerSettingsForBuildTarget(group);
                if (!manager.activeLoaders.Any(x => x is OpenXRLoader) && !XRPackageMetadataStore.AssignLoader(manager, typeof(OpenXRLoader).FullName, group))
                    throw new Exception("Could not enable OpenXR for " + group);
                general.SettingsForBuildTarget(group).InitManagerOnStart = true;
                if (OpenXRSettings.GetSettingsForBuildTargetGroup(group) == null)
                {
                    var t = AppDomain.CurrentDomain.GetAssemblies().Select(a => a.GetType("UnityEditor.XR.OpenXR.OpenXRPackageSettings")).FirstOrDefault(a => a != null);
                    t?.GetMethod("GetOrCreateInstance", BindingFlags.Public | BindingFlags.Static)?.Invoke(null, null);
                }
                FeatureHelpers.RefreshFeatures(group);
                var settings = OpenXRSettings.GetSettingsForBuildTargetGroup(group);
                if (!settings)
                    throw new Exception("OpenXR settings unavailable. Check Package Manager.");
                var touch = settings.GetFeature<OculusTouchControllerProfile>();
                if (touch != null)
                {
                    touch.enabled = true;
                    EditorUtility.SetDirty(touch);
                }
                if (group == BuildTargetGroup.Android)
                {
                    var quest = settings.GetFeature<MetaQuestFeature>();
                    if (quest != null)
                    {
                        quest.enabled = true;
                        EditorUtility.SetDirty(quest);
                    }
                }
                EditorUtility.SetDirty(settings);
                EditorUtility.SetDirty(manager);
                EditorUtility.SetDirty(general.SettingsForBuildTarget(group));
            }
            PlayerSettings.SetScriptingBackend(UnityEditor.Build.NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel29;
            PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevel34;
            PlayerSettings.Android.preferredInstallLocation = AndroidPreferredInstallLocation.Auto;
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.LandscapeLeft;
            PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android, false);
            PlayerSettings.SetGraphicsAPIs(BuildTarget.Android, new[] { GraphicsDeviceType.Vulkan });
            PlayerSettings.Android.forceInternetPermission = true;
            PlayerSettings.bundleVersion = "4.1.1";
            PlayerSettings.Android.bundleVersionCode = 16;
            EditorUtility.SetDirty(general);
            AssetDatabase.SaveAssets();
            Debug.Log("OpenXR configured. Check XR Plug-in Management > Project Validation before deploying.");
        }
        [MenuItem("Untitled Hunting Game/Build/Windows desktop")]
        public static void PC()
        {
            var config = XRGeneralSettingsPerBuildTarget.XRGeneralSettingsForBuildTarget(BuildTargetGroup.Standalone);
            if (config != null)
            {
                config.InitManagerOnStart = false;
                EditorUtility.SetDirty(config);
                AssetDatabase.SaveAssets();
            }
            Build(BuildTarget.StandaloneWindows64, "Builds/PC/UntitledHuntingGame.exe");
        }
        [MenuItem("Untitled Hunting Game/Build/Windows OpenXR")]
        public static void VR()
        {
            ConfigureVR();
            Build(BuildTarget.StandaloneWindows64, "Builds/VR/UntitledHuntingGameVR.exe");
        }
        [MenuItem("Untitled Hunting Game/Build/Quest APK")]
        public static void Quest()
        {
            ConfigureVR();
            if (!File.Exists("Assets/Plugins/Android/RidgeQuest.aar"))
                throw new Exception("Run Tools/QuestLobby.ps1 before building the Quest player.");
            EditorUserBuildSettings.buildAppBundle = false;
            Build(BuildTarget.Android, "Builds/Quest/HushRidge.apk");
        }
        static void Build(BuildTarget target, string dest)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(dest));
            var build = BuildPipeline.BuildPlayer(new BuildPlayerOptions { target = target, locationPathName = dest, scenes = new[] { Scene }, options = BuildOptions.None });
            if (build.summary.result != BuildResult.Succeeded)
                throw new Exception("Build failed. Inspect Editor.log and Project Validation.");
            if (target == BuildTarget.StandaloneWindows64)
                StageWindowsLobby(dest);
        }
        static void StageWindowsLobby(string dest)
        {
            string root = Path.GetDirectoryName(Application.dataPath);
            string node = Path.Combine(root, "Lobby", "node_modules", "node-win-x64", "bin", "node.exe");
            if (!File.Exists(node))
                throw new UnityEditor.Build.BuildFailedException("Install multiplayer dependencies first with npm ci --prefix Lobby --ignore-scripts --os=win32 --cpu=x64");
            var start = new System.Diagnostics.ProcessStartInfo
            {
                FileName = Application.platform == RuntimePlatform.WindowsEditor ? node : "node",
                WorkingDirectory = root,
                Arguments = $"Lobby/package.cjs \"{Path.GetDirectoryName(dest)}\" \"{Path.GetFileName(dest)}\"",
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardError = true
            };
            using (var process = System.Diagnostics.Process.Start(start))
            {
                string error = process.StandardError.ReadToEnd();
                process.WaitForExit();
                if (process.ExitCode != 0)
                    throw new UnityEditor.Build.BuildFailedException("Windows multiplayer packaging failed. Run npm ci --prefix Lobby --ignore-scripts --os=win32 --cpu=x64 and rebuild.\n" + error);
            }
        }
    }
    public class AtlasImport : AssetPostprocessor
    {
        void OnPreprocessTexture()
        {
            if (!assetPath.EndsWith("/Textures/Print.png"))
                return;
            var t = (TextureImporter)assetImporter;
            t.mipmapEnabled = false;
            t.textureCompression = TextureImporterCompression.Uncompressed;
            t.alphaIsTransparency = true;
            t.wrapMode = TextureWrapMode.Clamp;
        }
    }
}
