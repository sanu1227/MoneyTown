using System;
using System.Globalization;
using System.IO;
using UnityEngine;

namespace Sillyeok
{
    internal static class NewsPrint
    {
        // Render at the paper's own resolution, isolated from the main camera
        // and the UI. Nothing from the desktop or the lobby enters the image.
        public static Texture2D Render(FestivalGame art,Font hand,NewsCut[] cuts,int index)
            => Render(art,b=>NewsLayout.Compose(b,hand,cuts,index));

        public static Texture2D Render(FestivalGame art,Font hand,ParkPhoto photo)
            => Render(art,b=>photo.Compose(b,hand));

        internal static Texture2D Render(FestivalGame art,Action<Board> compose)
        {
            const int width=1600,height=900;
            var old=RenderTexture.active;
            var root=new GameObject("파도랜드 인쇄소");
            Camera cam=null;
            RenderTexture page=null;
            Texture2D copy=null;
            try {
                root.transform.position=new Vector3(0,0,-100);
                cam=root.AddComponent<Camera>();
                cam.enabled=false;
                cam.clearFlags=CameraClearFlags.SolidColor;
                cam.backgroundColor=Color.black;
                cam.orthographic=true;
                cam.orthographicSize=height*.5f;
                cam.nearClipPlane=.1f;
                cam.farClipPlane=3;
                cam.allowHDR=false;
                cam.allowMSAA=false;
                page=RenderTexture.GetTemporary(width,height,24,RenderTextureFormat.ARGB32);
                cam.targetTexture=page;
                var paper=new Board(root.transform,art,cam);
                compose(paper);
                Canvas.ForceUpdateCanvases();
                cam.Render();
                RenderTexture.active=page;
                copy=new Texture2D(width,height,TextureFormat.RGB24,false);
                copy.ReadPixels(new Rect(0,0,width,height),0,0,false);
                copy.Apply(false,false);
                return copy;
            }
            catch {
                if(copy) UnityEngine.Object.Destroy(copy);
                throw;
            }
            finally {
                RenderTexture.active=old;
                if(cam) cam.targetTexture=null;
                if(page) RenderTexture.ReleaseTemporary(page);
                root.SetActive(false);
                UnityEngine.Object.Destroy(root);
            }
        }

        public static string Save(Texture2D page,string folder,bool photo=false,bool comic=false,bool pass=false)
        {
            var bytes=page.EncodeToPNG();
            if(bytes==null || bytes.Length==0) throw new IOException("Empty front page");
            Directory.CreateDirectory(folder);
            string time=DateTime.Now.ToString("yyyyMMdd_HHmmss_fff",CultureInfo.InvariantCulture);
            string name=(pass?"파도랜드_사원증_":comic?"실력겜_블랙박스_":photo?"파도랜드_기념사진_":"파도일보_")+time+"_"+Guid.NewGuid().ToString("N").Substring(0,6)+".png";
            string path=Path.Combine(folder,name);
            string temp=path+".tmp";
            bool created=false;
            try {
                using(var output=new FileStream(temp,FileMode.CreateNew,FileAccess.Write,FileShare.None)) {
                    created=true;
                    output.Write(bytes,0,bytes.Length);
                    output.Flush(true);
                }
                File.Move(temp,path);
                created=false;
                return name;
            } finally {
                if(created) {
                    try { File.Delete(temp); }
                    catch(IOException) {}
                    catch(UnauthorizedAccessException) {}
                }
            }
        }
    }
}
