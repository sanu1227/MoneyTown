using UnityEngine;
using UnityEngine.UI;

namespace Sillyeok
{
    public sealed partial class FestivalGame
    {
        // A reaction shot belongs only to the slow replay. Keep the live
        // wind-up neutral even though the simulation already knows the end.
        void FinalPortraits(HitBeat beat)
        {
            if(feedback!=2 || !beat.Recap || !beat.Thrown || beat.Age>=8.2f ||
                Street || ShowingHistory || !ui.CutReady) return;
            var h=beat.Hit;
            bool win=h.To<0;
            int lead=win?h.From:h.To;
            if(lead<0) return;
            float time=beat.Age;
            float open=Smooth(time/1.02f)*(1-Smooth((time-5.7f)/2.5f));
            if(open<.008f) return;
            var target=Body(h.To);
            // For an ally knockout, keep the entire victim side clear.
            // In a duet both prints face the same center of attention.
            bool pair=win && h.Partner>=0 && h.Partner!=lead;
            // Follow the side of the launching foot, not the extremity of
            // the lunge. A long dash can briefly cross the center line.
            bool left=win?Body(lead).Ground.x-Body(lead).Stride.x*beat.Thrust<800:floorContact.x>800;
            PortraitWing(lead,win,left,target,time,open,0);
            if(pair) PortraitWing(h.Partner,true,!left,target,time,open*Smooth((time-.34f)/1.1f),1);
        }

        void PortraitWing(int seat,bool happy,bool left,Figure target,float time,float open,int slot)
        {
            if(open<.008f) return;
            // Use the landing point, rather than chasing the flying target.
            // The number can drift with the body but must never cross a tear.
            float room=left?Mathf.Min(takeoffX,floorContact.x):1600-Mathf.Max(takeoffX,floorContact.x);
            room-=Mathf.Max(138,target.Size*.53f);
            if(numberRect.width>0)
                room=Mathf.Min(room,(left?numberRect.xMin:1600-numberRect.xMax)-48);
            if(room<292) return;
            float side=Mathf.Min(534,room);
            int hero=Weapon(seat);
            ui.CutPortrait(hero,happy,left,slot,side,Mathf.Min(room+26,side*1.28f),open,time/8.2f);
        }
    }

    public sealed partial class Board
    {
        readonly Shader cutShader=Resources.Load<Shader>("FinalCut");
        internal bool CutReady => cutShader!=null && cutShader.isSupported;
        readonly Material[] plates=new Material[2];
        readonly RawImage[] portraits=new RawImage[2];
        static readonly int Crop=Shader.PropertyToID("_Crop");
        static readonly int PortraitPose=Shader.PropertyToID("_Pose");
        static readonly int Reel=Shader.PropertyToID("_Reel");
        static readonly int Curtain=Shader.PropertyToID("_Curtain");
        static readonly int Edge=Shader.PropertyToID("_Edge");
        static readonly int Paper=Shader.PropertyToID("_Paper");
        static readonly Vector2[] eyes={
            new Vector2(.588f,.41f),new Vector2(.559f,.43f),
            new Vector2(.538f,.453f),new Vector2(.426f,.362f)
        };

        void ClearPortraits()
        {
            for(int i=0;i<portraits.Length;i++) {
                if(portraits[i]!=null) portraits[i].material=null;
                portraits[i]=null;
            }
        }

        internal void CutPortrait(int hero,bool happy,bool left,int slot,float side,float span,float open,float t)
        {
            if(plates[slot]==null) plates[slot]=new Material(cutShader);
            var mat=plates[slot];
            float y=431-side*.48f+(slot==1?32:0);
            var frame=Take(active.Drawings,ref active.ImageCount,left?0:1600-span,0,span,900,White,open,0);
            portraits[slot]=frame;
            var atlas=textures[happy?"GroupWin":"GroupLoss"];
            frame.texture=atlas;
            // Keep the soft matte the height of the stage while the face
            // and paper move in a square cropped to the safe impact area.
            float ratio=span/side;
            frame.uvRect=new Rect(left?0:ratio,1+(y-900)/side,left?ratio:-ratio,900/side);
            mat.SetFloat(Curtain,ratio);
            float cell=PoseFrame.Cell,w=cell/atlas.width,h=cell/atlas.height;
            mat.SetVector(Crop,new Vector4(hero%2*w,1-hero/2*h,w,-h));
            var face=eyes[hero];
            mat.SetVector(PortraitPose,new Vector4(face.x,face.y,hero<2?1:-1,.86f-.11f*t));
            float upper=hero>1?1:PoseFrame.HairSplit/cell-hero;
            float lower=hero>1?1:PoseFrame.ShoulderSplit/cell-hero;
            mat.SetVector(Reel,new Vector4(open,t,upper,lower));
            var hue=SparkColors.For(hero);
            mat.SetVector(Edge,RGB(happy?hue.Fire:0xe21944));
            mat.SetVector(Paper,RGB(happy?hue.Core:0xff9b46));
            frame.material=mat;
        }
#if FESTIVAL_PROBE
        internal int CloseUps => portraits[0]==null?0:portraits[1]==null?1:2;
        internal bool CutClear(Rect letters)
        {
            if(letters.width<=0) return true;
            foreach(var portrait in portraits) {
                if(portrait==null) continue;
                var rect=portrait.rectTransform;
                float x=rect.anchoredPosition.x,w=rect.sizeDelta.x*.5f;
                if(x+w+8>letters.xMin && x-w-8<letters.xMax) return false;
            }
            return true;
        }
#endif
    }
}
