using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Sillyeok.Editor
{
    public static class FestivalBuild
    {
        const string PathToScene="Assets/Scenes/Festival.unity";
        const string Lettering="Assets/Fortune/Art/Gaegu-Bold.ttf";
        static readonly string[] Art={"Poster","Festival","Club","Gong","Fan","Wing","Rivals","Tiger","Broadcast","ShoeStall",
            "Windup","Finish","RivalHit","MarketGate","DrumCourt","Keepsakes"};

        [MenuItem("실력겜/경기장 열기")]
        public static void Open()
        {
            if(!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            if(File.Exists(PathToScene)) {
                EditorSceneManager.OpenScene(PathToScene);
                return;
            }
            var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
            var camera=new GameObject("Main Camera").AddComponent<Camera>();
            camera.tag="MainCamera";
            camera.clearFlags=CameraClearFlags.SolidColor;
            camera.orthographic=true;
            camera.backgroundColor=new Color32(12,11,28,255);
            camera.gameObject.AddComponent<AudioListener>();
            var game=new GameObject("복작시장 장원전").AddComponent<FestivalGame>();
            game.lettering=AssetDatabase.LoadAssetAtPath<Font>(Lettering);
            game.atlas=new Texture2D[Art.Length];
            for(int i=0;i<Art.Length;i++) {
                var path="Assets/Fortune/Art/"+Art[i]+".png";
                game.atlas[i]=AssetDatabase.LoadAssetAtPath<Texture2D>(path);
                if(!game.atlas[i]) throw new FileNotFoundException(path);
            }
            if(!EditorSceneManager.SaveScene(scene,PathToScene)) throw new IOException(PathToScene);
        }

        public static void Build() => Run(false);
        public static void BuildQA() => Run(true);

        static void Run(bool verify)
        {
            if(!File.Exists(PathToScene)) Open();
            var stage=EditorSceneManager.OpenScene(PathToScene);
            var controller=UnityEngine.Object.FindFirstObjectByType<FestivalGame>();
            if(!stage.IsValid() || !controller || !Camera.main || controller.atlas.Length!=Art.Length)
                throw new InvalidOperationException("경기장, 카메라 또는 원화 목록을 확인하세요.");
            if(!controller.lettering) throw new FileNotFoundException(Lettering);
            for(int i=0;i<Art.Length;i++)
                if(!controller.atlas[i] || controller.atlas[i].name!=Art[i]) throw new FileNotFoundException(Art[i]);
            string folder=verify?"FestivalQA":"Festival";
            var args=Environment.GetCommandLineArgs();
            int output=Array.IndexOf(args,"-festivalOutput");
            string dest=output>=0 ? args[output+1] : Path.Combine("..","dist",folder);
            string exe=Path.GetFullPath(Path.Combine(dest,"Sillyeok.exe"));
            Directory.CreateDirectory(Path.GetDirectoryName(exe));
            string company=PlayerSettings.companyName,product=PlayerSettings.productName,version=PlayerSettings.bundleVersion;
            int width=PlayerSettings.defaultScreenWidth,height=PlayerSettings.defaultScreenHeight;
            bool resize=PlayerSettings.resizableWindow,background=PlayerSettings.runInBackground;
            bool timings=PlayerSettings.enableFrameTimingStats;
            var mode=PlayerSettings.fullScreenMode;
            try {
                PlayerSettings.companyName="Bokjak";
                PlayerSettings.productName=verify?"FestivalChecks":"실력겜";
                PlayerSettings.bundleVersion="0.13.0";
                PlayerSettings.defaultScreenWidth=1280;
                PlayerSettings.defaultScreenHeight=720;
                PlayerSettings.fullScreenMode=FullScreenMode.Windowed;
                PlayerSettings.resizableWindow=true;
                PlayerSettings.runInBackground=true;
                if(verify) PlayerSettings.enableFrameTimingStats=true;
                var result=BuildPipeline.BuildPlayer(new BuildPlayerOptions {
                    scenes=new[]{PathToScene},locationPathName=exe,target=BuildTarget.StandaloneWindows64,
                    options=BuildOptions.None,
                    extraScriptingDefines=verify?new[]{"FESTIVAL_PROBE"}:Array.Empty<string>()
                });
                if(result.summary.result!=BuildResult.Succeeded) throw new InvalidOperationException(result.summary.result.ToString());
                Debug.Log("SILLYEOK_BUILD_OK "+exe);
            } finally {
                PlayerSettings.companyName=company;
                PlayerSettings.productName=product;
                PlayerSettings.bundleVersion=version;
                PlayerSettings.defaultScreenWidth=width;
                PlayerSettings.defaultScreenHeight=height;
                PlayerSettings.fullScreenMode=mode;
                PlayerSettings.resizableWindow=resize;
                PlayerSettings.runInBackground=background;
                PlayerSettings.enableFrameTimingStats=timings;
                AssetDatabase.SaveAssets();
            }
        }
    }
}
