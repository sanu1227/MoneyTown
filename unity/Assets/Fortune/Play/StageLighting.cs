using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Sillyeok
{
    public sealed partial class Board
    {
        readonly Shader floorShader=Resources.Load<Shader>("PulseFloor");
        readonly Shader paperShader=Resources.Load<Shader>("NeonPaper");
        Material neonPaper;
        static readonly int Window=Shader.PropertyToID("_Window");
        static readonly int Strike=Shader.PropertyToID("_Strike");
        static readonly int Wave=Shader.PropertyToID("_Wave");
        static readonly int Deck=Shader.PropertyToID("_Deck");
        static readonly int Tint=Shader.PropertyToID("_Tint");
        static readonly int Lamp=Shader.PropertyToID("_Lamp");
        static readonly int Incident=Shader.PropertyToID("_Incident");
        readonly List<Material> footlights=new List<Material>(8);
        readonly List<RawImage> illuminated=new List<RawImage>(8);
        Material wash;
        RawImage stage;
        Vector2 backdropOffset,lampSource;
        Vector4 lampTint;
        float lampPower;
        internal bool LightingCast {get;set;}

        // RawImages are also used for menus and portrait photos. Unbind the
        // temporary lights before any pool slot can serve a different purpose.
        void ResetStage()
        {
            if(stage!=null && stage.material==wash) stage.material=null;
            stage=null;
            ClearPortraits();
            foreach(var image in illuminated) image.material=null;
            illuminated.Clear();
            lampPower=0;
            LightingCast=false;
#if FESTIVAL_PROBE
            Wakes=0;
#endif
        }

        void ReleaseStage()
        {
            foreach(var material in footlights) Object.Destroy(material);
            foreach(var plate in plates) if(plate!=null) Object.Destroy(plate);
            if(wash!=null) Object.Destroy(wash);
            if(neonPaper!=null) Object.Destroy(neonPaper);
        }

        internal void RememberStage()
        {
            stage=active.Drawings[active.ImageCount-1];
            backdropOffset=ArenaOffset;
        }

        static Vector4 RGB(int color) =>
            new Vector4((color>>16)/255f,((color>>8)&255)/255f,(color&255)/255f,1);

        internal void LightStage(Vector2 center,Vector2 feet,float size,SparkColors hue,
            float light,float travel,float strength,float clock,float darken,bool moving)
        {
            if(light<=.007f || light<lampPower) return;
            lampPower=light;
            lampSource=center;
            lampTint=Vector4.Lerp(RGB(hue.Fire),RGB(hue.Core),.42f);
            if(stage==null || !floorShader || !floorShader.isSupported) return;
            if(wash==null) wash=new Material(floorShader);
            var uv=stage.uvRect;
            center+=ArenaOffset-backdropOffset;
            feet+=ArenaOffset-backdropOffset;
            wash.SetVector(Window,new Vector4(uv.x,uv.y,uv.width,uv.height));
            wash.SetVector(Strike,new Vector4(center.x,center.y,light,moving?1:0));
            wash.SetVector(Wave,new Vector4(travel,strength,clock,darken));
            wash.SetVector(Deck,new Vector4(feet.x,feet.y,size,light));
            wash.SetVector(Tint,lampTint);
            stage.material=wash;
        }

        Material LightSlot(RawImage image,Rect uv)
        {
            int id=illuminated.Count;
            if(id==footlights.Count) footlights.Add(new Material(streetInk));
            var m=footlights[id];
            illuminated.Add(image);
            m.SetVector(CellBounds,new Vector4(Mathf.Min(uv.x,uv.xMax),Mathf.Min(uv.y,uv.yMax),
                Mathf.Max(uv.x,uv.xMax),Mathf.Max(uv.y,uv.yMax)));
            m.SetColor(StrokeColor,Color.clear);
            image.material=m;
            return m;
        }

        void LightBody(RawImage image,Rect uv,float x,float y,float w,float h,float angle)
        {
            var m=LightSlot(image,uv);
            m.SetVector(Wake,Vector4.zero);
            ApplyLamp(m,uv,x,y,w,h,angle);
        }

        static Vector2 IntoSprite(Vector2 d,float angle)
        {
            float c=Mathf.Cos(angle*Mathf.Deg2Rad),s=Mathf.Sin(angle*Mathf.Deg2Rad);
            return new Vector2(d.x*c-d.y*s,-d.y*c-d.x*s);
        }

        static readonly int Wake=Shader.PropertyToID("_Wake");

        // One expanded quad and one material slot per moving silhouette.
        // Each sample stays within its own padded cell, even for a flipped
        // or tilted character. No render texture or past-frame buffer.
        internal void AfterImage(int hero,int pose,bool left,Vector2 foot,float size,
            float angle,Vector2 travel,float alpha)
        {
            if(!StreetInkReady) return;
            string sheet=PoseFrame.CrewSheet(hero,pose);
            int index=PoseFrame.CrewCell(hero,pose);
            var frame=PoseFrame.At(sheet,index);
            var atlas=textures[sheet];
            bool flip=PoseFrame.CrewFlip(hero,pose,left);
            Rect uv=FrameUV(frame,atlas,flip);
            float unit=size/PoseFrame.Cell;
            float w=(frame.Right-frame.Left)*unit,h=(frame.Bottom-frame.Top)*unit;

            var move=IntoSprite(travel,angle);
            float dx=move.x*uv.width/w,dy=move.y*uv.height/h;
            float padX=Mathf.Abs(move.x),padY=Mathf.Abs(move.y);
            var hue=SparkColors.For(hero);
            var image=Take(active.Drawings,ref active.ImageCount,
                foot.x-w*.5f-padX,foot.y-(frame.Ground-frame.Top)*unit-padY,
                w+2*padX,h+2*padY,hue.Core,alpha,angle);
            image.texture=atlas;
            float u=padX*uv.width/w,v=padY*uv.height/h;
            image.uvRect=new Rect(uv.x-u,uv.y-v,uv.width+2*u,uv.height+2*v);
            var m=LightSlot(image,uv);
            m.SetVector(Lamp,RGB(hue.Fire));
            m.SetVector(Wake,new Vector4(dx,dy,1/uv.width,1/uv.height));
#if FESTIVAL_PROBE
            Wakes++;
#endif
        }

        void ApplyLamp(Material m,Rect uv,float x,float y,float w,float h,float angle)
        {
            if(!LightingCast || lampPower<=0) {
                m.SetVector(Lamp,Vector4.zero);
                return;
            }
            // Undo screen y, the drawing's rotation and horizontal flip.
            // The rim should always face the light, even during a tumble.
            var d=lampSource-new Vector2(x+w*.5f,y+h*.5f);
            float intensity=lampPower/(1+d.sqrMagnitude/128000);
            d=d.sqrMagnitude<1?Vector2.left:d.normalized;
            var from=IntoSprite(d,angle);
            m.SetVector(Lamp,new Vector4(lampTint.x,lampTint.y,lampTint.z,intensity));
            m.SetVector(Incident,new Vector4(from.x*Mathf.Sign(uv.width),from.y,
                Mathf.Abs(uv.width/w),Mathf.Abs(uv.height/h)));
        }
#if FESTIVAL_PROBE
        internal int SparkVertices {
            get {
                int vertices=0;
                for(int i=0;i<used;i++)
                    for(int j=0;j<groups[i].SparkCount;j++) vertices+=groups[i].Sparks[j].DrawnVertices;
                return vertices;
            }
        }
        internal bool Refracting => FloorLit && wash.GetVector(Strike).w>0;
        internal bool FlareReady => neonPaper!=null && paperShader.isSupported;
        internal bool FloorLit => stage!=null && wash!=null && stage.material==wash && floorShader.isSupported;
        internal int LitBodies => illuminated.Count-Wakes;
        internal int Wakes {get;private set;}
#endif
    }
}
