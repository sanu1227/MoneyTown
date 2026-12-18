using UnityEngine;
using static Sillyeok.Board;

namespace Sillyeok
{
    public sealed partial class FestivalGame
    {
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

        static Vector2 Spoke(float a) => new Vector2(Mathf.Cos(a),Mathf.Sin(a));

        // Live and replay share HitBeat.Motion, including contact freeze. The
        // pair keeps its motif even when it heals the other side by mistake.
        void DuoBurst(HitBeat beat,Vector2 point)
        {
            if(feedback==0 || beat.Motion>=8) return;
            float t=beat.Motion/8;
            float reach=t*(2-t);
            float opacity=feedback*.5f*(1-Smooth((t-.28f)/.72f));
            float size=(beat.Hit.To<0?1:.71f)*(feedback==1?.80f:1);
            float r=(54+83*reach)*size;
            int kind=DuoId(beat.Hit.From,beat.Hit.Partner);
            switch(kind) {
                case Duo.Mallet:
                    Ripple(point,r*2.32f,1,0x30e6ff,opacity);
                    Ripple(point,r*1.78f,1,0xffc50b,opacity*.85f);
                    for(int side=-1;side<=1;side+=2) {
                        var end=point+new Vector2(side,-.69f)*r;
                        Slash(point,end+new Vector2(side*.5f,0)*r,end*1.35f-point*.35f,27,0,opacity);
                    }
                    break;
                case Duo.Powder:
                    Flour(point,r,t,size,opacity);
                    break;
                case Duo.Parcel:
                    Wings(point,r,0,opacity);
                    for(int side=-1;side<=1;side+=2) {
                        var tip=point+new Vector2(side,.74f)*r;
                        Slash(point,point+new Vector2(side*.23f,1.06f)*r,tip,31,0,opacity);
                    }
                    break;
                case Duo.Plum:
                    Ripple(point,r*1.74f,1,0xffcf3e,opacity);
                    Blossom(point,r,t,opacity);
                    break;
                case Duo.Dawn:
                    Wings(point,r,-.22f,opacity);
                    Ripple(point,r*1.91f,.88f,0x50d7ff,opacity);
                    Ripple(point+Vector2.down*(.25f*r),r*1.45f,.84f,Milk,opacity);
                    break;
                case Duo.Gale:
                    Gust(point,r,t,opacity);
                    break;
            }
        }

        void Ripple(Vector2 p,float span,float height,int color,float opacity)
        {
            ui.Oval(p.x,p.y,span,span*height,Ink,11,opacity);
            ui.Oval(p.x,p.y,span,span*height,color,6,opacity);
        }

        void Flour(Vector2 p,float r,float t,float size,float alpha)
        {
            ui.Dust(p.x,p.y+r*.29f,-1,1.51f*r,r*.74f,alpha);
            ui.Dust(p.x,p.y+r*.29f,1,1.51f*r,r*.74f,alpha);
            for(int i=0;i<9;i++) {
                var dir=Spoke(3.28f+i*.36f);
                var at=p+dir*r*(.81f+(i%3)*.28f);
                at.y+=r*(t*t*1.30f-.07f);
                float tilt=i*31+t*169;
                float w=(i%3==0?27:19)*size;
                ui.Box(at.x-w*.5f,at.y-w*.45f,w,.9f*w,Ink,0,alpha,tilt);
                w*=.72f;
                ui.Box(at.x-w*.5f,at.y-w*.45f,w,.9f*w,i%3==0?Sun:Milk,0,alpha,tilt);
            }
        }

        void Wings(Vector2 p,float r,float slope,float opacity)
        {
            for(int side=-1;side<=1;side+=2) for(int i=0;i<3;i++) {
                var a=p+new Vector2(side*.20f,(i-1)*.17f)*r;
                var c=p+new Vector2(side*.95f,.14f+.25f*i+slope)*r;
                var tip=p+new Vector2(side*(1.51f-.19f*i),-.91f+.45f*i+slope)*r;
                ui.Stroke(a,c,tip,32,Ink,opacity);
                ui.Stroke(a,c,tip,24,0xa140ff,opacity);
                ui.Stroke(a,c,tip,13,White,opacity);
            }
        }

        void Blossom(Vector2 p,float r,float t,float opacity)
        {
            for(int i=0;i<5;i++) {
                var dir=Spoke(i*1.256637f+.64f*t-1.57f);
                var a=p+dir*(r*.18f);
                var b=p+dir*r*1.4f;
                var bend=p+(dir+Behind(dir)*.21f)*r;
                ui.Stroke(a,bend,b,52,Ink,opacity);
                ui.Stroke(a,bend,b,42,0xe40055,opacity);
                ui.Stroke(a,bend,b,23,0xffe4ef,opacity);
            }
        }

        void Gust(Vector2 p,float r,float t,float opacity)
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
            }
        }
    }
}
