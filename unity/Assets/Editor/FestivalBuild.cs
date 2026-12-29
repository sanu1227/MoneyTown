using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Sillyeok.Editor
{
    internal sealed class FestivalTextureImporter : AssetPostprocessor
    {
        public override uint GetVersion() => 6;
        void OnPostprocessTexture(Texture2D source)
        {
            if(!FestivalBuild.Packed(assetPath) || context.selectedBuildTarget!=BuildTarget.StandaloneWindows64) return;
            Pack(source);
            source.wrapMode=TextureWrapMode.Clamp;
            source.filterMode=FilterMode.Trilinear;
        }

        static int Block(int size) => (size+3)&~3;

        // Convert top-left sprite coordinates to Unity's bottom-up storage.
        // The extra edge texels repeat the border and never move a frame.
        static Color32[] Extend(Color32[] src,int width,int height,int bottom)
        {
            int stride=Block(width),rows=Block(height);
            if(stride==width && rows==height) return src;
            var copy=new Color32[stride*rows];
            for(int i=0;i<rows;i++) {
                int row=Math.Min(height-1,Math.Max(0,i-bottom))*width;
                Array.Copy(src,row,copy,i*stride,width);
                for(int j=width;j<stride;j++) copy[i*stride+j]=src[row+width-1];
            }
            return copy;
        }

        static void Pack(Texture2D source)
        {
            int w=source.width,h=source.height;
            int stride=Block(w),height=Block(h);
            var pixels=Extend(source.GetPixels32(),w,h,height-h);
            if(!source.Reinitialize(stride,height,TextureFormat.RGBA32,true))
                throw new InvalidDataException("Cannot align "+source.name);
            source.SetPixels32(pixels);
            source.Apply(true,false);
            // The encoder requires a power of two for an entire mip chain.
            // Encode each level as one independent block-aligned surface.
            var packed=new byte[source.mipmapCount][];
            for(int level=0;level<packed.Length;level++) {
                int a=Math.Max(1,stride>>level),b=Math.Max(1,height>>level);
                var tex=new Texture2D(Block(a),Block(b),TextureFormat.RGBA32,false);
                try {
                    tex.SetPixels32(level==0?pixels:Extend(source.GetPixels32(level),a,b,0));
                    tex.Apply(false,false);
                    EditorUtility.CompressTexture(tex,TextureFormat.BC7,TextureCompressionQuality.Best);
                    if(tex.format!=TextureFormat.BC7) throw new InvalidDataException("BC7 "+source.name);
                    packed[level]=tex.GetRawTextureData();
                } finally {
                    UnityEngine.Object.DestroyImmediate(tex);
                }
            }
            if(!source.Reinitialize(stride,height,TextureFormat.BC7,true))
                throw new InvalidDataException("Cannot install "+source.name);
            for(int level=0;level<packed.Length;level++) source.SetPixelData(packed[level],level);
            source.Apply(false,false);
        }
    }

    // Store the unpadded area in the scene being processed. This leaves the
    // scene on disk, original art, poses and their authored hit points intact.
    internal sealed class FestivalImageBounds : IProcessSceneWithReport
    {
        public int callbackOrder => 0;
        public void OnProcessScene(UnityEngine.SceneManagement.Scene scene,BuildReport report)
        {
            if(scene.path!=FestivalBuild.PathToScene) return;
            foreach(var root in scene.GetRootGameObjects()) {
                var game=root.GetComponentInChildren<FestivalGame>(true);
                if(!game) continue;
                game.visiblePixels=new Vector2Int[game.atlas.Length];
                for(int i=0;i<game.atlas.Length;i++)
                    game.visiblePixels[i]=FestivalBuild.ContentSize(game.atlas[i]);
            }
        }
    }

    public static class FestivalBuild
    {
        internal const string PathToScene="Assets/Scenes/Festival.unity";
        const string Lettering="Assets/Fortune/Art/Gaegu-Bold.ttf";
        const string IconPath="Assets/Fortune/AfterHours/Bite.png";
        const string Park="AfterHours/", Crew="ClosingCrew/";
        static readonly string[] Art={Crew+"Poster",Park+"GrandPrize",Crew+"Gunwoo",Crew+"Haena",Crew+"Bori",Crew+"Sihu",
            Park+"Rivals",Park+"Plush",Park+"Broadcast",Crew+"LastTicket",Crew+"Windup",Crew+"Finish",Park+"RivalHit",
            Park+"Boardwalk",Park+"Bumpers",Park+"Keepsakes",Crew+"Turnstile",Crew+"Refund",
            Crew+"GroupWin",Crew+"GroupLoss",Park+"PierSunset",
            "NightArt/NightCast0","NightArt/NightCast1","NightArt/NightCast2","NightArt/NightCast3","NightArt/NightCast4","NightArt/NightCast5",
            "NightArt/Lagoon","NightArt/Backstage","NightArt/Blackout","NightArt/Fireworks","NightArt/Daybreak",
            "NightArt/NightItem0","NightArt/NightItem1","NightArt/NightItem2",
            "NightArt/NightItem3","NightArt/NightItem4","NightArt/NightItem5",
            "NightArt/NightItem6","NightArt/NightItem7","NightArt/NightItem8",
            "NightArt/NightItem9","NightArt/NightItem10","NightArt/NightItem11",
            "NightArt/NightItem12","NightArt/NightItem13",
            "NightArt/TokenArcade","NightArt/PlushDepot","NightArt/Carousel","NightArt/Pinball",
            "NightArt/GlassTunnel","NightArt/PiratePier","NightArt/IceCave","NightArt/RaceBuoys",
            "NightArt/SnackBar","NightArt/RefundDesk","NightArt/SortingRoom","NightArt/Canteen",
            "NightArt/MirrorHall","NightArt/HauntedInn","NightArt/Cinema","NightArt/ClockTower",
            "NightArt/Parade","NightArt/Rooftop","NightArt/Concert","NightArt/BalloonFair",
            "NightArt/Ferry","NightArt/CircleLine","NightArt/Gondola","NightArt/Runway",
            "NightArt/NightItem14","NightArt/NightItem15","NightArt/Coach",
            "NightArt/LastRide","NightArt/GoldTicket","NightArt/AfterShift",
            "NightArt/TrailPrizes","NightArt/TrailCoins","NightArt/TrailStitches","NightArt/TrailPonies","NightArt/TrailSpring",
            "NightArt/TrailSurf","NightArt/TrailReef","NightArt/TrailCannons","NightArt/TrailGlacier","NightArt/TrailTurbo",
            "NightArt/TrailNacho","NightArt/TrailLost","NightArt/TrailQueue","NightArt/TrailBelts","NightArt/TrailLunch",
            "NightArt/TrailPrism","NightArt/TrailBoo","NightArt/TrailFilm","NightArt/TrailCogs","NightArt/TrailAtom",
            "NightArt/TrailSamba","NightArt/TrailSparks","NightArt/TrailAntenna","NightArt/TrailEncore","NightArt/TrailFloat",
            "NightArt/TrailStation","NightArt/TrailPort","NightArt/TrailRail","NightArt/TrailAltitude","NightArt/TrailHangar",
            "NightArt/Visitors","NightArt/Habits","NightArt/Detours","NightArt/Booths","NightArt/Transfers",
            Crew+"Cheer",Crew+"Dismay",Crew+"Flub",Crew+"Brace",
            Crew+"Drive",Crew+"Smash",Crew+"Crumple",Park+"RivalSquash"};

        static string ArtPath(int index) => "Assets/Fortune/"+Art[index]+".png";

        // Only process the art attached to this particular Windows player.
        // Small item icons already have their own 1024 px BC7 importer.
        internal static bool Packed(string path)
        {
            if(!path.StartsWith("Assets/Fortune/",StringComparison.Ordinal) ||
                path.StartsWith("Assets/Fortune/NightArt/NightItem",StringComparison.Ordinal)) return false;
            for(int i=0;i<Art.Length;i++) if(ArtPath(i)==path) return true;
            return false;
        }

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
            var game=new GameObject("파도랜드  마지막 한 장").AddComponent<FestivalGame>();
            game.lettering=AssetDatabase.LoadAssetAtPath<Font>(Lettering);
            game.atlas=new Texture2D[Art.Length];
            for(int i=0;i<Art.Length;i++) {
                var path=ArtPath(i);
                game.atlas[i]=AssetDatabase.LoadAssetAtPath<Texture2D>(path);
                if(!game.atlas[i]) throw new FileNotFoundException(path);
            }
            if(!EditorSceneManager.SaveScene(scene,PathToScene)) throw new IOException(PathToScene);
        }

        internal static Vector2Int ContentSize(Texture2D texture)
        {
            string path=AssetDatabase.GetAssetPath(texture);
            if(!Packed(path)) return new Vector2Int(texture.width,texture.height);
            var importer=(TextureImporter)AssetImporter.GetAtPath(path);
            importer.GetSourceTextureWidthAndHeight(out int width,out int height);
            return new Vector2Int(width,height);
        }

        // Available to CI without creating another player or staging tree.
        public static void CheckArtwork()
        {
            int padded=0;
            long bytes=0;
            // Missing scene references also drop the source from the isolated
            // Windows build. Catch them before paying for texture readback.
            if(Application.isBatchMode) LoadArena();
            var audit=new FestivalInkAudit();
            for(int i=0;i<Art.Length;i++) {
                var item=AssetDatabase.LoadAssetAtPath<Texture2D>(ArtPath(i));
                if(!item) throw new FileNotFoundException(ArtPath(i));
                CheckPacking(item);
                CheckFrames(item);
                Vector2Int view=ContentSize(item);
                if(Packed(ArtPath(i))) audit.Compare(item,view,ArtPath(i));
                if(view.x!=item.width || view.y!=item.height) padded++;
                for(int m=0;m<item.mipmapCount;m++) {
                    int w=Math.Max(1,item.width>>m),h=Math.Max(1,item.height>>m);
                    bytes+=16L*((w+3)/4)*((h+3)/4);
                }
            }
            Debug.Log("FESTIVAL_ART_OK textures="+Art.Length+" padded="+padded+" bc7Bytes="+bytes+audit.Report());
        }

        static void CheckPacking(Texture2D texture)
        {
            var content=ContentSize(texture);
            if(texture.format!=TextureFormat.BC7 || texture.isReadable ||
                texture.width!=((content.x+3)&~3) || texture.height!=((content.y+3)&~3) ||
                texture.mipmapCount!=1+Mathf.FloorToInt(Mathf.Log(Mathf.Max(texture.width,texture.height),2)))
                throw new InvalidDataException(texture.name+" · BC7 그림 크기 또는 밉맵 오류 "+
                    texture.width+"x"+texture.height+" "+texture.format+" "+texture.mipmapCount);
        }
        public static void Build() => Run(false);
        public static void BuildQA() => Run(true);

        // Check the artist's source without making any player texture readable.
        static void CheckFrames(Texture2D asset)
        {
            var content=ContentSize(asset);
            bool cast=asset.name.StartsWith("NightCast",StringComparison.Ordinal);
            bool icons=asset.name.StartsWith("NightItem",StringComparison.Ordinal);
            if(cast || icons) {
                if(icons) {
                    var importer=(TextureImporter)AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(asset));
                    importer.GetSourceTextureWidthAndHeight(out int ow,out int oh);
                    if(ow!=1254 || oh!=1254 || asset.mipmapCount<2 || asset.format!=TextureFormat.BC7)
                        throw new InvalidDataException(asset.name+" · 1254 원본과 Windows BC7 밉맵을 확인하세요. "+asset.format);
                }
                int w=cast?1122:1024,h=cast?1402:1024;
                if(content.x!=w || content.y!=h || asset.isReadable)
                    throw new InvalidDataException(asset.name+" · 원정 그림 크기와 읽기 설정을 확인하세요.");
                return;
            }
            if(asset.name=="Visitors" || asset.name=="Habits" || asset.name=="Detours" || asset.name=="Booths" || asset.name=="Transfers") {
                if(asset.width!=1536 || asset.height!=1024 || asset.isReadable)
                    throw new InvalidDataException(asset.name+" · 여섯 칸 그림의 크기와 읽기 설정을 확인하세요.");
                return;
            }
            bool group=asset.name=="GroupWin" || asset.name=="GroupLoss";
            if(!group && !PoseFrame.HasPoses(asset.name)) return;
            int side=2*PoseFrame.Cell, checkedPixels=0;
            var source=new Texture2D(2,2,TextureFormat.RGBA32,false);
            try {
                if(!ImageConversion.LoadImage(source,File.ReadAllBytes(AssetDatabase.GetAssetPath(asset))) ||
                    source.width!=side || source.height!=side || content.x!=side || content.y!=side)
                    throw new InvalidDataException(asset.name+" · 스프라이트 시트 크기를 확인하세요.");
                var pixels=source.GetPixels32();
                if(group) {
                    // Reserve a strip of transparent pixels along every cut for bilinear sampling.
                    for(int y=0;y<side;y++) {
                        int seam=y<PoseFrame.Shoulders?PoseFrame.HairSplit:
                            y<PoseFrame.Cell?PoseFrame.ShoulderSplit:PoseFrame.Cell;
                        for(int x=0;x<side;x++) {
                            if(pixels[(side-y-1)*side+x].a<40) continue;
                            if(Math.Abs(y-PoseFrame.Cell)<5 || Math.Abs(x-seam)<5 ||
                                (Math.Abs(y-PoseFrame.Shoulders)<5 && x>=PoseFrame.HairSplit && x<PoseFrame.ShoulderSplit))
                                throw new InvalidDataException(asset.name+" · 사진 경계에 그림이 닿았어요. "+x+", "+y);
                        }
                    }
                    return;
                }
                foreach(var c in pixels) if(c.a>=40) checkedPixels++;
                for(int i=0;i<4;i++) {
                    var f=PoseFrame.At(asset.name,i);
                    if(f.Left<0 || f.Top<0 || f.Right>side || f.Bottom>side ||
                       f.Ground<=f.Top || f.Ground>f.Bottom || f.Bottom-f.Ground>32)
                        throw new InvalidDataException(asset.name+" · 발 위치 또는 경계 "+i);
                    int ink=0;
                    for(int y=f.Top;y<f.Bottom;y++) for(int x=f.Left;x<f.Right;x++) {
                        if(pixels[(side-y-1)*side+x].a<40) continue;
                        if(x==f.Left || x==f.Right-1 || y==f.Top || y==f.Bottom-1)
                            throw new InvalidDataException(asset.name+" · 동작 테두리에 그림이 닿았어요. "+i);
                        ink++;
                    }
                    if(ink<10000) throw new InvalidDataException(asset.name+" · 비어 있는 동작 "+i);
                    checkedPixels-=ink;
                }
                if(checkedPixels!=0) throw new InvalidDataException(asset.name+" · 동작이 겹치거나 잘렸어요.");
            } finally { UnityEngine.Object.DestroyImmediate(source); }
        }

        static FestivalGame LoadArena()
        {
            var stage=EditorSceneManager.OpenScene(PathToScene);
            var controller=UnityEngine.Object.FindFirstObjectByType<FestivalGame>();
            if(!stage.IsValid() || !controller || !Camera.main)
                throw new InvalidOperationException("경기장 또는 기본 카메라를 확인하세요.");
            int count=controller.atlas?.Length ?? 0;
            if(count!=Art.Length)
                throw new InvalidDataException($"{PathToScene}에 연결한 원화 {count}장, 빌드 목록 {Art.Length}장. atlas를 확인하세요.");
            if(!controller.lettering) throw new FileNotFoundException(Lettering);
            for(int i=0;i<Art.Length;i++) {
                var texture=controller.atlas[i];
                string file=ArtPath(i);
                if(!texture || texture.name!=Path.GetFileName(Art[i]) || AssetDatabase.GetAssetPath(texture)!=file)
                    throw new FileNotFoundException($"{PathToScene} atlas[{i}]에 {file}을 연결하세요.",file);
            }
            return controller;
        }

        static void Run(bool verify)
        {
            if(!File.Exists(PathToScene)) Open();
            var controller=LoadArena();
            foreach(var texture in controller.atlas) {
                CheckPacking(texture);
                if(verify) CheckFrames(texture);
            }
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
            var icon=AssetDatabase.LoadAssetAtPath<Texture2D>(IconPath);
            if(!icon || icon.width!=icon.height || icon.width<256)
                throw new InvalidOperationException("정사각형 별사탕 아이콘이 필요합니다. "+IconPath);
            var desktop=NamedBuildTarget.Standalone;
            var oldIcons=PlayerSettings.GetIcons(desktop,IconKind.Application);
            var sizes=PlayerSettings.GetIconSizes(desktop,IconKind.Application);
            if(sizes.Length==0) throw new InvalidOperationException("Windows 아이콘 크기 목록이 비어 있습니다.");
            try {
                PlayerSettings.SetIcons(desktop,Array.ConvertAll(sizes,_=>icon),IconKind.Application);
                Debug.Log("SILLYEOK_ICON "+icon.width+" -> "+string.Join(", ",sizes));
                PlayerSettings.companyName="Bokjak";
                PlayerSettings.productName=verify?"FestivalChecks":"실력겜";
                PlayerSettings.bundleVersion="0.95.0";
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
                File.WriteAllText(Path.Combine(Path.GetDirectoryName(exe),"festival.version"),PlayerSettings.bundleVersion);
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
                PlayerSettings.SetIcons(desktop,oldIcons,IconKind.Application);
                AssetDatabase.SaveAssets();
            }
        }
    }
}
