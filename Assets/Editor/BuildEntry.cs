using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace AfterTheKnock.EditorTools
{
    public static class BuildEntry
    {
        public const string ScenePath = "Assets/Scenes/Shelter.unity";
        public const string VerifiedBuildPath = "Builds/Windows-Verified/AfterTheKnock.exe";

        [MenuItem("После стука/Подготовить сцену")]
        public static void Prepare()
        {
            AfterTheKnock.BasementConcreteTextureImport.Prepare();
            AfterTheKnock.BunkerDoorImport.EnsureImported();
            CandleholderImport.Prepare();
            ReadyEnvironmentPropsImport.Prepare();
            ArtecWaterPumpImport.Prepare();
            Directory.CreateDirectory("Assets/Scenes");
            // Procedural room materials use Shader.Find at runtime. Keep their
            // shader in Resources so a standalone build cannot strip it.
            Directory.CreateDirectory("Assets/Resources/Materials");
            const string materialPath = "Assets/Resources/Materials/ShelterStandard.mat";
            if (AssetDatabase.LoadAssetAtPath<Material>(materialPath) == null)
            {
                var shader = Shader.Find("Standard");
                if (shader == null) throw new InvalidOperationException("Standard shader unavailable");
                AssetDatabase.CreateAsset(new Material(shader) { name = "ShelterStandard" }, materialPath);
            }
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var viewType = Type.GetType("AfterTheKnock.ShelterView, Assembly-CSharp");
            if (viewType == null) throw new InvalidOperationException("ShelterView presentation is missing");
            new GameObject("Shelter").AddComponent(viewType);
            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            PlayerSettings.companyName = "Shelter Prototype";
            PlayerSettings.productName = "После стука";
            PlayerSettings.defaultScreenWidth = 1920;
            PlayerSettings.defaultScreenHeight = 1080;
            PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
            PlayerSettings.runInBackground = true;
            PlayerSettings.resizableWindow = true;
            PlayerSettings.colorSpace = ColorSpace.Linear;
            PlayerSettings.SetScriptingBackend(UnityEditor.Build.NamedBuildTarget.Standalone, ScriptingImplementation.Mono2x);
            PlayerSettings.SetApiCompatibilityLevel(UnityEditor.Build.NamedBuildTarget.Standalone, ApiCompatibilityLevel.NET_Standard);
            AssetDatabase.SaveAssets();
            Debug.Log("PREPARE_OK: Unity shelter scene configured.");
        }

        [MenuItem("После стука/Собрать Windows")]
        public static void BuildWindows()
        { BuildTo("Builds/Windows-Verified"); }

        public static void BuildWindowsScripts()
        {
            if(!File.Exists("Builds/Windows-Verified/AfterTheKnock_Data/data.unity3d"))throw new InvalidOperationException("A full Windows build is required before a script-only update.");
            BuildTo("Builds/Windows-Verified",true);
        }

        // Keep the currently running baseline intact during opening playtests.
        public static void BuildOpeningCandidateScripts()
        {
            const string candidate=".runtime/opening-playability/candidate";
            if(!File.Exists(candidate+"/AfterTheKnock_Data/data.unity3d"))throw new InvalidOperationException("Copy the verified Windows build into the opening candidate directory first.");
            BuildTo(candidate,true);
        }

        public static void BuildModernization()
        { BuildTo("Builds/Windows-Modernization"); }

        [MenuItem("После стука/Собрать тестировщика")]
        public static void BuildTester()
        { BuildTo("Builds/Windows-Tester",false,true); }

        public static void BuildTesterScripts()
        {
            if(!File.Exists("Builds/Windows-Tester/AfterTheKnock-Tester_Data/data.unity3d"))throw new InvalidOperationException("A full tester build is required before updating its scripts.");
            BuildTo("Builds/Windows-Tester",true,true);
        }

        public static void BuildTesterCandidate()
        { BuildTo(".runtime/tester-candidate",false,true); }

        public static void BuildTesterCandidateScripts()
        {
            if(!File.Exists(".runtime/tester-candidate/AfterTheKnock-Tester_Data/data.unity3d"))throw new InvalidOperationException("A full tester candidate is required before updating its scripts.");
            BuildTo(".runtime/tester-candidate",true,true);
        }

        static void BuildTo(string outputDirectory,bool scriptsOnly=false,bool tester=false)
        {
            if(!scriptsOnly)Prepare();
            string buildScene=ScenePath;
            if(tester)
            {
                buildScene="Assets/Scenes/Tester.unity";
                if(!scriptsOnly)
                {
                    var view=UnityEngine.Object.FindFirstObjectByType<AfterTheKnock.ShelterView>();
                    view.gameObject.AddComponent<AfterTheKnock.TesterBuildMarker>();
                    EditorSceneManager.SaveScene(SceneManager.GetActiveScene(),buildScene);
                }
            }
            Directory.CreateDirectory(outputDirectory);
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions {
                scenes = new[] { buildScene },
                locationPathName = outputDirectory+(tester?"/AfterTheKnock-Tester.exe":"/AfterTheKnock.exe"),
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.CompressWithLz4HC|(scriptsOnly?BuildOptions.BuildScriptsOnly:BuildOptions.None)
            });
            if (report.summary.result != UnityEditor.Build.Reporting.BuildResult.Succeeded)
                throw new Exception("Windows build failed: " + report.summary.result);
            File.WriteAllText(outputDirectory+"/README.txt", "ПОСЛЕ СТУКА — Unity Windows build\r\nЗапуск: AfterTheKnock.exe\r\nПереносите папку целиком. Интернет и Unity Editor для игры не нужны.\r\nСправка и управление доступны в главном меню.\r\nF5: ручной слот 1. Пауза: три ручных слота и автосохранения.\r\nПараметры изображения, текст и клавиши настраиваются отдельно.\r\n");
            if(tester)File.WriteAllText(outputDirectory+"/README.txt","ПОСЛЕ СТУКА — ТЕСТИРОВЩИК\r\nЗапуск: AfterTheKnock-Tester.exe. Переносите папку целиком.\r\nСразу открывается каталог: механики, анимации, диалоги, все тексты, сюжет и события, комнаты и свет.\r\nF1 — вернуться в каталог из любой сцены. Заново — сбросить выбранную проверку.\r\nВ текстах поиск применяется клавишей Enter; доступны полный текст и игровая печать с пагинацией.\r\nСохранения тестировщика находятся в отдельном tester-profile. Unity и интернет не нужны.\r\n");
            if(tester)
            {
                Directory.CreateDirectory(outputDirectory+"/Feedback");
                File.AppendAllText(outputDirectory+"/README.txt","\r\nЗАМЕЧАНИЯ\r\nF2 — зафиксировать текущий экран. Выделите область мышью; комментарий по желанию.\r\n«Сохранить и продолжить» сохраняет отчёт, копирует просьбу исправить в буфер обмена и возвращает к тому же месту проверки. Вставьте сообщение в чат.\r\nПапка Feedback содержит исходный снимок, снимок с выделением, комментарий и состояние игры.\r\nДиалог, камера, незаконченные действия и прокрутка сохраняются; во время замечания проверка стоит на паузе.\r\n");
            }
            Directory.CreateDirectory(outputDirectory+"/Licenses");
            foreach(string file in new[]{"SOURCE.json","LICENSE.txt"}){string source="Assets/Resources/Audio/Toolbox/"+file;if(File.Exists(source))File.Copy(source,outputDirectory+"/Licenses/Toolbox-"+file,true);}
            foreach(string source in new[]{"docs/POLYHAVEN_CANDLEHOLDERS.json","docs/READY_ENVIRONMENT_MODELS.json","docs/ARTEC_WATER_PUMP.json","docs/basement-concrete-provenance.json","docs/source-assets/vault-door/SOURCE.md"})
                if(File.Exists(source))File.Copy(source,outputDirectory+"/Licenses/"+Path.GetFileName(source),true);
            foreach(string file in new[]{"ATTRIBUTION.txt","LICENSE.txt","metal-provenance.json"}){string source="Assets/Resources/Environment/ArtecWaterPump/"+file;if(File.Exists(source))File.Copy(source,outputDirectory+"/Licenses/Artec-Water-Pump-"+file,true);}
            foreach(string file in Directory.GetFiles("Assets/Resources/Fonts","*.txt"))File.Copy(file,outputDirectory+"/Licenses/"+Path.GetFileName(file),true);
            if(File.Exists("Assets/PolyHavenModels/LICENSE.txt"))File.Copy("Assets/PolyHavenModels/LICENSE.txt",outputDirectory+"/Licenses/PolyHaven-CC0.txt",true);
            if(File.Exists("docs/POLYHAVEN_MODELS.json"))File.Copy("docs/POLYHAVEN_MODELS.json",outputDirectory+"/Licenses/PolyHaven-Models.json",true);
            foreach(string file in new[]{"MIXKIT_LICENSE.txt","KENNEY_LICENSE.txt"}){string source="Assets/Resources/Audio/Mixkit/"+file;if(File.Exists(source))File.Copy(source,outputDirectory+"/Licenses/"+file,true);}
            if(File.Exists("docs/ENVIRONMENT_AUDIO_SOURCES.json"))File.Copy("docs/ENVIRONMENT_AUDIO_SOURCES.json",outputDirectory+"/Licenses/Environment-Audio-Sources.json",true);
            if(File.Exists("docs/USER_ENVIRONMENT_AUDIO_SOURCES.json"))File.Copy("docs/USER_ENVIRONMENT_AUDIO_SOURCES.json",outputDirectory+"/Licenses/User-Environment-Audio-Sources.json",true);
            if(File.Exists("Assets/Resources/Audio/UserEnvironment/GENERATOR_CC0.txt"))File.Copy("Assets/Resources/Audio/UserEnvironment/GENERATOR_CC0.txt",outputDirectory+"/Licenses/Generator-CC0.txt",true);
            Debug.Log("BUILD_OK: " + report.summary.totalSize + " bytes, " + report.summary.totalTime);
            if(tester)EditorSceneManager.OpenScene(ScenePath);
        }
    }
}
