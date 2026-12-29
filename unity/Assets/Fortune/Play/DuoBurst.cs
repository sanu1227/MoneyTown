using UnityEngine;
using static Sillyeok.Board;

namespace Sillyeok
{
    public sealed partial class FestivalGame
    {
        // Keep the badge below the rival's paws when there is enough room.
        // Ease between arcs so a moving pair cannot snap the string across the screen.
        static float CordBend(Vector2 a,Vector2 b,float rivalSize)
        {
            float length=Vector2.Distance(a,b);
            var mid=(a+b)*.5f;
            float normal=Mathf.Min(102,length*.18f)*(1-2*Smooth((mid.y-525)/108));
            float across=1-Smooth((Mathf.Abs(mid.x-OpponentX)-rivalSize*.43f-14)/93);
            float drop=Mathf.Min(Mathf.Min(302,length*.55f),2*(OpponentY+65-mid.y));
            return Mathf.Lerp(normal,Mathf.Max(normal,drop),across);
        }

        // The two ends tug together on the same quadratic as the ground cord.
        // This pass is under the fighters. It never points to a future target.
        void KnotCrest(Vector2 start,Vector2 end,float bend,float t)
        {
            float tug=Smooth((t-.12f)*2.3f);
            if(tug<=0) return;
            float position=.5f+.04f*Mathf.Sin(t*12)*Hop(t);
            Vector2 center=Vector2.Lerp(start,end,position)+Vector2.up*(.5f*bend*Hop(position));
            int id=DuoId(game.Actor,game.Partner);
            float size=(94+19*Hop(tug))*tug;
            ui.Crest(center,size,id,-13+11*Mathf.Sin(7*t),Mathf.Min(1,tug*2));
        }

        void DrawCord(Vector2 a,Vector2 mid,Vector2 b,float alpha)
        {
            ui.Stroke(a,mid,b,12,Ink,alpha);
            ui.Stroke(a,mid,b,7,Sun,alpha);
            ui.Stroke(a,mid,b,2,Milk,alpha);
        }

        // The same curve as BindPair, clipped from the crest back to each shoe.
        // FlightTrail bends downward for a positive bow, the cord bends up.
        static FlightTrail ReturningCord(Vector2 a,Vector2 b,float bend,float t) =>
            new FlightTrail(a,b,-bend,.5f*(1-Smooth(t)),1);

        void UnbindPair(HitBeat beat)
        {
            var h=beat.Hit;
            if(feedback==0 || h==null || h.From<0 || h.Partner<0 || h.Order!=0 ||
                h.Cause!=Technique.Duet || beat.Age< -HitBeat.Flight || beat.Landed) return;
            float t=Mathf.Clamp01(1+beat.Age/HitBeat.Flight);
            var a=Body(h.From).Ground;
            var b=Body(h.Partner).Ground;
            float bend=CordBend(a,b,Body(-1).Size);
            var middle=(a+b)*.5f;
            var center=middle+Vector2.up*(bend*.5f);
            float fade=1-Smooth(t);
            float scale=94,angle=-13+11*Mathf.Sin(7);
            if(feedback==1) DrawCord(a,middle+Vector2.up*bend,b,.96f*fade);
            else {
                float alpha=.96f*(1-Smooth((t-.45f)/.55f));
                for(int i=0;i<2;i++) {
                    var strand=ReturningCord(i==0?a:b,i==0?b:a,bend,t);
                    DrawCord(strand.Tail,strand.Control,strand.Tip,alpha);
                    int hero=game.Players[i==0?h.From:h.Partner].Hero;
                    float r=13*Hop(t);
                    if(r<=1) continue;
                    var p=strand.Tip;
                    ui.Box(p.x-r,p.y-r,2*r,2*r,Ink,0,alpha,45);
                    ui.Box(p.x-r*.67f,p.y-r*.67f,1.34f*r,1.34f*r,Colors[hero],0,alpha,45);
                }
                scale=(94+43*Hop(t))*fade;
                angle+=29*Smooth(t);
            }
            int kind=DuoId(h.From,h.Partner);
            if(scale>1) ui.Crest(center,scale,kind,angle,fade);
#if FESTIVAL_PROBE
            cordRelease=t;
            cordSize=scale;
            cordPair=kind;
#endif
        }

        static Vector2 Spoke(float a) => new Vector2(Mathf.Cos(a),Mathf.Sin(a));

        // Live and replay share HitBeat.Motion, including contact freeze. The
        // pair keeps its motif even when it heals the other side by mistake.
        void DuoBurst(HitBeat beat,Vector2 point)
        {
            if(feedback==0 || beat.Motion>=8) return;
            if(stageLights!=null && stageLights.DuetId>=0) return;
            float t=beat.Motion/8;
            float reach=t*(2-t);
            float opacity=feedback*.5f*(1-Smooth((t-.28f)/.72f));
            float size=(beat.Hit.To<0?1:.71f)*(feedback==1?.80f:1);
            // At the hit, show the outer edge of the duet past the
            // crew silhouette. Keep its final spread and timing unchanged.
            float start=54*size;
            if(beat.Hit.To>=0) start=Mathf.Min(118*size,Mathf.Max(start,Body(beat.Hit.To).Size*.54f));
            float r=Mathf.Lerp(start,137*size,reach);
            int kind=DuoId(beat.Hit.From,beat.Hit.Partner);
            switch(kind) {
                case Duo.MalletBeat:
                    Ripple(point,r*2.32f,1,0x30e6ff,opacity);
                    Ripple(point,r*1.78f,1,0xffc50b,opacity*.85f);
                    for(int side=-1;side<=1;side+=2) {
                        var end=point+new Vector2(side,-.69f)*r;
                        Slash(point,end+new Vector2(side*.5f,0)*r,end*1.35f-point*.35f,27,0,opacity);
                    }
                    break;
                case Duo.PopSmash:
                    Kernels(point,r,t,size,opacity);
                    break;
                case Duo.WhistleHammer:
                    WhistleWaves(point,r,0,opacity);
                    for(int side=-1;side<=1;side+=2) {
                        var tip=point+new Vector2(side,.74f)*r;
                        Slash(point,point+new Vector2(side*.23f,1.06f)*r,tip,31,0,opacity);
                    }
                    break;
                case Duo.PopBeat:
                    Ripple(point,r*1.74f,1,0xffcf3e,opacity);
                    PopRhythm(point,r,t,size,opacity);
                    break;
                case Duo.WhistleBeat:
                    WhistleWaves(point,r,-.22f,opacity);
                    Ripple(point,r*1.91f,.88f,0x50d7ff,opacity);
                    Ripple(point+Vector2.down*(.25f*r),r*1.45f,.84f,Milk,opacity);
                    break;
                case Duo.PopWhistle:
                    Gust(point,r,t,size,opacity);
                    break;
            }
        }

        void Ripple(Vector2 p,float span,float height,int color,float opacity)
        {
            ui.Oval(p.x,p.y,span,span*height,Ink,11,opacity);
            ui.Oval(p.x,p.y,span,span*height,color,6,opacity);
        }

        void Kernels(Vector2 p,float r,float t,float size,float alpha)
        {
            ui.Dust(p.x,p.y+r*.29f,-1,1.51f*r,r*.74f,alpha);
            ui.Dust(p.x,p.y+r*.29f,1,1.51f*r,r*.74f,alpha);
            for(int i=0;i<9;i++) {
                var dir=Spoke(3.28f+i*.36f);
                var at=p+dir*r*(.81f+(i%3)*.28f);
                at.y+=r*(t*t*1.30f-.07f);
                float tilt=i*31+t*169;
                float w=(i%3==0?42:31)*size;
                ui.Prop(ParkProp.Kernel,at,w,w,tilt,alpha);
            }
        }

        void WhistleWaves(Vector2 p,float r,float slope,float opacity)
        {
            for(int side=-1;side<=1;side+=2) for(int i=0;i<2;i++) {
                float span=.83f+.49f*i;
                var a=p+new Vector2(side*span,-.64f*span+slope)*r;
                var c=p+new Vector2(side*span*1.57f,slope)*r;
                var b=p+new Vector2(side*span,.64f*span+slope)*r;
                ui.Stroke(a,c,b,24,Ink,opacity);
                ui.Stroke(a,c,b,17,0xa140ff,opacity);
                ui.Stroke(a,c,b,8,i==0?White:Sun,opacity);
            }
        }

        void PopRhythm(Vector2 p,float r,float t,float size,float opacity)
        {
            Ripple(p,r*2.52f,1,0x30e6ff,opacity);
            for(int i=0;i<6;i++) {
                var dir=Spoke(i*Mathf.PI/3+.75f*t-1.57f);
                var tip=p+dir*(r*1.27f);
                float w=(i%2==0?43:33)*size;
                ui.Prop(ParkProp.Kernel,tip,w,w,i*60-t*73,opacity);
            }
        }

        void Gust(Vector2 p,float r,float t,float size,float opacity)
        {
            for(int i=0;i<3;i++) {
                var dir=Spoke(i*2.094395f+3.7f*t);
                var a=p+dir*r*.51f;
                var bend=p+(dir*.65f+Behind(dir)*2.25f)*r;
                var b=p-dir*1.09f*r;
                ui.Stroke(a,bend,b,33,Ink,opacity);
                ui.Stroke(a,bend,b,25,0x7131c5,opacity);
                ui.Stroke(a,bend,b,14,Aqua,opacity);
                var trail=bend*.78f+p*.22f;
                ui.Stroke(a,trail,b-dir*r*.16f,7,Sun,opacity);
                ui.Prop(ParkProp.Kernel,b,41*size,41*size,i*120+220*t,opacity);
            }
        }
    }
}
