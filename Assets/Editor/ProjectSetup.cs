// Ustawienie projektu pod gogle Meta Quest 3 i budowanie pliku APK.
//
// Po otwarciu projektu ten skrypt sam sprawdza ustawienia XR (OpenXR, obsługa Meta Quest,
// profile kontrolerów) i uzupełnia brakujące. To samo robią polecenia z menu „Sierpień 80”.
// Z wiersza poleceń: -executeMethod Sierpien80.EditorTools.ProjectSetup.BuildFromCommandLine
using System;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.XR.Management;
using UnityEditor.XR.Management.Metadata;
using UnityEditor.XR.OpenXR.Features;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.XR.Management;
using UnityEngine.XR.OpenXR;

namespace Sierpien80.EditorTools
{
    [InitializeOnLoad]
    public static class ProjectSetup
    {
        const string ScenePath = "Assets/Scenes/Main.unity";
        const string LoaderSettingsKey = "com.unity.xr.management.loader_settings";
        const string OpenXRLoaderType = "UnityEngine.XR.OpenXR.OpenXRLoader";
        const string ApkPath = "Build/Sierpien80.apk";
        const string ReportPath = "Build/raport-budowania.txt";
        const int MaxAttempts = 6;

        static readonly string[] FeatureIds =
        {
            "com.unity.openxr.feature.metaquest",
            "com.unity.openxr.feature.input.oculustouch",
            "com.unity.openxr.feature.input.metaquestplus",
        };

        static int attempts;
        static bool xrReadyAtBuild = true;
        const string XRWarning = "Uwaga: ustawień XR nie udało się uzupełnić do końca. Aplikacja może uruchomić się w goglach jako płaskie okno. " +
                                 "Zamknij Unity, otwórz projekt ponownie i zbuduj jeszcze raz.";

        static ProjectSetup()
        {
            if (!Application.isBatchMode)
            {
                EditorApplication.delayCall += AutoConfigure;
            }
        }

        static void AutoConfigure()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || BuildPipeline.isBuildingPlayer)
            {
                return;
            }
            if (EditorApplication.isCompiling || EditorApplication.isUpdating)
            {
                EditorApplication.delayCall += AutoConfigure;
                return;
            }
            string note;
            bool ready = Configure(out note);
            attempts += 1;
            if (!ready && attempts < MaxAttempts)
            {
                // Pakiet OpenXR zakłada swoje ustawienia chwilę po imporcie: próba jest ponawiana.
                EditorApplication.delayCall += AutoConfigure;
            }
            else if (!ready)
            {
                Debug.LogWarning("Sierpień 80: ustawień XR nie udało się uzupełnić automatycznie. " + note +
                                 " Użyj menu „Sierpień 80 > 1. Ustaw projekt pod gogle”.");
            }
        }

        [MenuItem("Sierpień 80/1. Ustaw projekt pod gogle")]
        public static void ConfigureFromMenu()
        {
            string note;
            bool ready = Configure(out note);
            Debug.Log("Sierpień 80: " + note);
            EditorUtility.DisplayDialog("Sierpień 80", ready ? "Projekt jest ustawiony pod gogle.\n\n" + note : "Nie wszystko udało się ustawić.\n\n" + note, "OK");
        }

        [MenuItem("Sierpień 80/2. Zbuduj plik APK")]
        public static void BuildFromMenu()
        {
            string summary;
            bool ok = Build(false, out summary);
            EditorUtility.DisplayDialog("Sierpień 80", (ok ? "Plik APK jest gotowy: " + ApkPath : "Budowanie nie powiodło się.") +
                                        (ok && !xrReadyAtBuild ? "\n\n" + XRWarning : "") + "\n\n" + summary, "OK");
        }

        [MenuItem("Sierpień 80/3. Zbuduj i uruchom na goglach")]
        public static void BuildAndRunFromMenu()
        {
            string summary;
            bool ok = Build(true, out summary);
            if (!ok)
            {
                EditorUtility.DisplayDialog("Sierpień 80", "Budowanie nie powiodło się.\n\n" + summary, "OK");
            }
            else if (!xrReadyAtBuild)
            {
                EditorUtility.DisplayDialog("Sierpień 80", XRWarning + "\n\n" + summary, "OK");
            }
        }

        /// <summary>Wejście dla trybu wsadowego: ustawia projekt, buduje APK i kończy pracę edytora.</summary>
        public static void BuildFromCommandLine()
        {
            string summary;
            bool ok = false;
            try
            {
                ok = Build(false, out summary);
            }
            catch (Exception error)
            {
                summary = "Wyjątek: " + error;
            }
            Debug.Log("Sierpień 80, wynik budowania: " + (ok ? "OK" : "BŁĄD") + "\n" + summary);
            EditorApplication.Exit(ok ? 0 : 1);
        }

        /// <summary>Wejście dla trybu wsadowego: tylko ustawienia, bez budowania.</summary>
        public static void ConfigureFromCommandLine()
        {
            string note;
            bool ready = Configure(out note);
            Debug.Log("Sierpień 80, ustawienia: " + (ready ? "OK" : "NIEPEŁNE") + "\n" + note);
            AssetDatabase.SaveAssets();
            EditorApplication.Exit(ready ? 0 : 1);
        }

        /// <summary>Uzupełnia ustawienia XR i gracza. Zwraca fałsz, gdy pakiet OpenXR nie jest jeszcze gotowy.</summary>
        public static bool Configure(out string note)
        {
            var log = new StringBuilder();
            bool ready = true;
            try
            {
                ConfigurePlayer(log);
                EnsureScene(log);
                ready = ConfigureXR(log);
                AssetDatabase.SaveAssets();
            }
            catch (Exception error)
            {
                ready = false;
                log.AppendLine("Wyjątek przy ustawianiu projektu: " + error.Message);
                Debug.LogException(error);
            }
            note = log.ToString();
            return ready;
        }

        static void ConfigurePlayer(StringBuilder log)
        {
            var android = NamedBuildTarget.Android;
            if (PlayerSettings.GetScriptingBackend(android) != ScriptingImplementation.IL2CPP)
            {
                PlayerSettings.SetScriptingBackend(android, ScriptingImplementation.IL2CPP);
                log.AppendLine("Zaplecze skryptów: IL2CPP.");
            }
            if (PlayerSettings.Android.targetArchitectures != AndroidArchitecture.ARM64)
            {
                PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
                log.AppendLine("Architektura: ARM64.");
            }
            if ((int)PlayerSettings.Android.minSdkVersion < 32)
            {
                PlayerSettings.Android.minSdkVersion = (AndroidSdkVersions)32;
                log.AppendLine("Najniższa wersja Androida: API 32.");
            }
            if (PlayerSettings.colorSpace != ColorSpace.Linear)
            {
                PlayerSettings.colorSpace = ColorSpace.Linear;
                log.AppendLine("Przestrzeń barw: liniowa.");
            }
            // Wymagania pakietu OpenXR dla gogli Meta Quest: wejście GameActivity i orientacja pozioma lewa.
            if (PlayerSettings.Android.applicationEntry != AndroidApplicationEntry.GameActivity)
            {
                PlayerSettings.Android.applicationEntry = AndroidApplicationEntry.GameActivity;
                log.AppendLine("Wejście aplikacji: GameActivity.");
            }
            if (PlayerSettings.defaultInterfaceOrientation != UIOrientation.LandscapeLeft)
            {
                PlayerSettings.defaultInterfaceOrientation = UIOrientation.LandscapeLeft;
                log.AppendLine("Orientacja: pozioma lewa.");
            }
            if (PlayerSettings.GetApplicationIdentifier(android) != "pl.sierpien80.demo")
            {
                PlayerSettings.SetApplicationIdentifier(android, "pl.sierpien80.demo");
                log.AppendLine("Nazwa pakietu: pl.sierpien80.demo.");
            }
            var apis = PlayerSettings.GetGraphicsAPIs(BuildTarget.Android);
            if (apis == null || apis.Length != 1 || apis[0] != GraphicsDeviceType.Vulkan)
            {
                PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android, false);
                PlayerSettings.SetGraphicsAPIs(BuildTarget.Android, new[] { GraphicsDeviceType.Vulkan });
                log.AppendLine("Interfejs graficzny: Vulkan.");
            }
        }

        static void EnsureScene(StringBuilder log)
        {
            var scenes = EditorBuildSettings.scenes;
            bool listed = false;
            foreach (var scene in scenes)
            {
                if (scene.path == ScenePath && scene.enabled)
                {
                    listed = true;
                }
            }
            if (!listed)
            {
                EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
                log.AppendLine("Scena do budowania: " + ScenePath + ".");
            }
        }

        static bool ConfigureXR(StringBuilder log)
        {
            const BuildTargetGroup group = BuildTargetGroup.Android;
            XRGeneralSettingsPerBuildTarget perTarget;
            EditorBuildSettings.TryGetConfigObject(LoaderSettingsKey, out perTarget);
            if (perTarget == null)
            {
                string[] found = AssetDatabase.FindAssets("t:XRGeneralSettingsPerBuildTarget");
                if (found.Length > 0)
                {
                    perTarget = AssetDatabase.LoadAssetAtPath<XRGeneralSettingsPerBuildTarget>(AssetDatabase.GUIDToAssetPath(found[0]));
                }
                if (perTarget == null)
                {
                    if (!AssetDatabase.IsValidFolder("Assets/XR"))
                    {
                        AssetDatabase.CreateFolder("Assets", "XR");
                    }
                    perTarget = ScriptableObject.CreateInstance<XRGeneralSettingsPerBuildTarget>();
                    AssetDatabase.CreateAsset(perTarget, "Assets/XR/XRGeneralSettingsPerBuildTarget.asset");
                    log.AppendLine("Założono ustawienia XR.");
                }
                EditorBuildSettings.AddConfigObject(LoaderSettingsKey, perTarget, true);
            }
            if (!perTarget.HasSettingsForBuildTarget(group))
            {
                perTarget.CreateDefaultSettingsForBuildTarget(group);
            }
            if (!perTarget.HasManagerSettingsForBuildTarget(group))
            {
                perTarget.CreateDefaultManagerSettingsForBuildTarget(group);
            }
            XRGeneralSettings general = perTarget.SettingsForBuildTarget(group);
            if (general != null && !general.InitManagerOnStart)
            {
                general.InitManagerOnStart = true;
                EditorUtility.SetDirty(general);
            }
            XRManagerSettings manager = perTarget.ManagerSettingsForBuildTarget(group);
            if (manager == null)
            {
                log.AppendLine("Brak ustawień dostawców XR dla Androida.");
                return false;
            }
            bool hasLoader = false;
            var loaders = manager.activeLoaders;
            if (loaders != null)
            {
                foreach (var loader in loaders)
                {
                    if (loader != null && loader.GetType().FullName == OpenXRLoaderType)
                    {
                        hasLoader = true;
                    }
                }
            }
            if (!hasLoader)
            {
                if (!XRPackageMetadataStore.AssignLoader(manager, OpenXRLoaderType, group))
                {
                    log.AppendLine("Nie udało się włączyć OpenXR dla Androida (pakiet jeszcze się ładuje?).");
                    return false;
                }
                log.AppendLine("Włączono OpenXR dla Androida.");
            }
            EditorUtility.SetDirty(manager);
            EditorUtility.SetDirty(perTarget);

            FeatureHelpers.RefreshFeatures(group);
            OpenXRSettings openXR = OpenXRSettings.GetSettingsForBuildTargetGroup(group);
            if (openXR == null)
            {
                log.AppendLine("Ustawienia OpenXR jeszcze nie istnieją.");
                return false;
            }
            if (openXR.renderMode != OpenXRSettings.RenderMode.SinglePassInstanced)
            {
                openXR.renderMode = OpenXRSettings.RenderMode.SinglePassInstanced;
            }
            bool complete = true;
            foreach (string id in FeatureIds)
            {
                var feature = FeatureHelpers.GetFeatureWithIdForBuildTarget(group, id);
                if (feature == null)
                {
                    log.AppendLine("Nie znaleziono funkcji OpenXR: " + id + ".");
                    complete = false;
                    continue;
                }
                if (!feature.enabled)
                {
                    feature.enabled = true;
                    log.AppendLine("Włączono funkcję OpenXR: " + feature.name + ".");
                }
                EditorUtility.SetDirty(feature);
            }
            EditorUtility.SetDirty(openXR);
            if (complete)
            {
                log.AppendLine("XR: OpenXR z obsługą Meta Quest i profilami kontrolerów Touch.");
            }
            return complete;
        }

        static bool Build(bool run, out string summary)
        {
            var text = new StringBuilder();
            string note;
            bool ready = Configure(out note);
            text.Append(note);
            if (!ready)
            {
                // Druga próba po odświeżeniu: pierwsze uruchomienie zakłada pliki ustawień.
                AssetDatabase.Refresh();
                ready = Configure(out note);
                text.Append(note);
            }
            xrReadyAtBuild = ready;
            if (!ready)
            {
                text.AppendLine(XRWarning);
            }
            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android)
            {
                EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Android, BuildTarget.Android);
            }
            EditorUserBuildSettings.buildAppBundle = false;
            Directory.CreateDirectory("Build");
            var options = new BuildPlayerOptions
            {
                scenes = new[] { ScenePath },
                target = BuildTarget.Android,
                targetGroup = BuildTargetGroup.Android,
                locationPathName = ApkPath,
                options = run ? BuildOptions.AutoRunPlayer : BuildOptions.None,
            };
            BuildReport report = BuildPipeline.BuildPlayer(options);
            BuildSummary result = report.summary;
            text.AppendLine("Wynik: " + result.result + ", błędy: " + result.totalErrors + ", ostrzeżenia: " + result.totalWarnings +
                            ", rozmiar: " + (result.totalSize / (1024 * 1024)) + " MB, czas: " + result.totalTime + ".");
            foreach (var step in report.steps)
            {
                foreach (var message in step.messages)
                {
                    if (message.type == LogType.Error || message.type == LogType.Exception)
                    {
                        text.AppendLine("[" + step.name + "] " + message.content);
                    }
                }
            }
            summary = text.ToString();
            try
            {
                File.WriteAllText(ReportPath, summary, Encoding.UTF8);
            }
            catch (IOException)
            {
                // Raport jest tylko ułatwieniem; jego brak nie zmienia wyniku budowania.
            }
            return result.result == BuildResult.Succeeded;
        }
    }
}
