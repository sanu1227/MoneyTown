using UnityEngine;
using static Sillyeok.Board;

namespace Sillyeok
{
    public sealed partial class FestivalGame
    {
        // Draw the rings and dust under the characters. None of these are collision tests.
        void DrawFloor(HitBeat beat,float tick,float wind)
        {
            if(ShowingHistory || beat.Recap) return;
            if(!Replay) {
                var s=game;
                var lead=Body(s.Actor);
                int hue=s.Double?Sun:s.Healing?0x75ff88:s.Actor<0?0xff6530:Colors[s.Players[s.Actor].Hero];
                float t=1-Mathf.Clamp01(wind/Technique.Windup(s.Cause,s.Spotlight));
                float r=lead.Size*(1.25f-.25f*t);
                var at=lead.Ground;
                float opacity=.60f+.37f*t;
                ui.Oval(at.x,at.y,r,r*.29f,Ink,8,opacity);
                ui.Oval(at.x,at.y,r,r*.29f,hue,4,opacity);
                if(s.Double) {
                    float flare=feedback>0?Hop(t):.55f;
                    for(int i=0;i<7;i++) {
                        float a=i*2*Mathf.PI/7;
                        float high=flare*(44+i%3*25);
                        var p=at+new Vector2(Mathf.Cos(a)*r*.5f,Mathf.Sin(a)*r*.14f);
                        ui.Stroke(p,p+new Vector2(6,-high*.65f),p+new Vector2(0,-high),9,Sun,.84f);
                    }
                }
                if(s.Actor<0 && s.Cause!=6 && !s.Healing && feedback>0) {
                    float charge=Smooth(1-wind/(s.Spotlight?22:14));
                    if(charge>0) ChargeBoss(at,charge);
                }
            }
            if(feedback==0) return;
            for(int i=0;i<game.Count;i++) {
                var p=game.Players[i];
                float t=(tick-p.MoveAt)/7;
                if(t<0 || t>1 || p.Verb==0 || p.Verb==5) continue;
                var start=new Vector2(p.StartX,p.StartY);
                var path=new Vector2(p.X,p.Y)-start;
                float fade=1-Smooth(t);
                bool dash=p.Verb==6;
                if(p.Verb>=7) {
                    var f=cast[i];
                    int shade=Colors[p.Hero];
                    float size=f.Size*(.25f+Smooth(t)*1.4f);
                    ui.Oval(f.Ground.x,f.Ground.y,size,size*.28f,Ink,8,fade);
                    ui.Oval(f.Ground.x,f.Ground.y,size,size*.28f,shade,5,fade);
                    float side=(f.Left?-1:1)*(p.Verb==7?1:-1);
                    for(int k=0;k<3;k++) {
                        float a=t*3.9f*side+k*2.0944f;
                        Vector2 At(float u) => f.Chest+new Vector2(Mathf.Cos(u),Mathf.Sin(u)*.84f)*f.Size*.67f;
                        ui.Stroke(At(a-side),At(a-.55f*side),At(a),15,Ink,fade);
                        ui.Stroke(At(a-side),At(a-.55f*side),At(a),10,shade,fade);
                        ui.Stroke(At(a-side),At(a-.55f*side),At(a),4,Milk,fade);
                    }
                } else if(path.sqrMagnitude>20) {
                    float side=path.x<0?1:-1;
                    for(int k=0;k<3;k++) {
                        var p0=start+new Vector2(side*(k*12+10),-5-k*4);
                        var p1=p0+new Vector2(side*(k+1)*11,-(4+k*7))*t;
                        float r=(dash?27:16)*(1-.19f*k)*(.55f+t);
                        ui.Oval(p1.x,p1.y,r*1.45f,r,Milk,0,fade*.76f);
                        if(dash) {
                            var a=p0+new Vector2(side*15,-k*19-12);
                            var b=a+path*t;
                            ui.Stroke(a,(a+b)*.5f+new Vector2(0,-30),b,9,White,fade);
                        }
                    }
                }
            }
        }

        void ChargeBoss(Vector2 at,float t)
        {
            if(game.Stage==0) {
                for(int k=0;k<3;k++) {
                    float alpha=Mathf.Clamp01(t*4-k*.54f);
                    float a=(k-1)*.99f+t*.54f;
                    Vector2 p=at+new Vector2(119*Mathf.Sin(a),-96-118*Mathf.Cos(a)*t);
                    ui.Oval(p.x,p.y,33,33,Ink,0,alpha);
                    ui.Oval(p.x,p.y,27,27,Sun,0,alpha);
                    ui.Box(p.x-5,p.y-5,10,10,Ink,0,alpha,t*180);
                }
            } else if(game.Stage==1) {
                for(int i=0;i<3;i++) {
                    float w=220+96*(1-t)+43*i;
                    ui.Oval(at.x,at.y,w,w*.35f,0x472365,8,t*.70f);
                    ui.Oval(at.x,at.y,w,w*.35f,0xffcf59,4,t);
                }
            } else {
                for(int k=-1;k<=1;k++) {
                    var p=at+new Vector2(24*k,-80);
                    ui.Stroke(p+new Vector2(156,-137*t),p+new Vector2(160,-36),p+new Vector2(149,27),12,Ink,t);
                    ui.Stroke(p+new Vector2(156,-137*t),p+new Vector2(160,-36),p+new Vector2(149,27),7,Sun,t);
                }
            }
        }

        // A partial reveal. Target and actual change remain unknown until contact.
        void Forecast(HitBeat beat,float wind)
        {
            if(Replay || ShowingHistory) return;
            var s=game;
            bool flying=beat.Hit!=null && !beat.Landed;
            int actor=flying?beat.Hit.From:s.Actor;
            int partner=flying?beat.Hit.Partner:s.Partner;
            bool gold=flying?beat.Hit.Double:s.Double;
            bool heal=flying?beat.Hit.Delta>=0:s.Healing;
            int cause=flying?beat.Hit.Cause:s.Cause;
            int band=gold || cause==Technique.Opener?Sun:heal?0x85ffab:0xff6371;
            string name=cause==Technique.Overtime?"끝장":partner>=0?Pair(actor,partner):NameOf(actor);
            string action=cause==Technique.Overtime?"추첨":(heal?"회복":"공격")+(gold?"  ×2":cause==Technique.Opener?"  ×3":"");
            if(cause==Technique.Echo) action="뒷북";
            if(cause==Technique.Bloom) action="꽃 회복";
            float length=Technique.Windup(cause,s.Spotlight);
            float left=flying?0:Mathf.Clamp01(wind/length);
            ui.Box(22,83,306,52,Ink,11);
            ui.Box(24,85,114,44,band,9);
            ui.Words(action,30,83,100,45,21,Ink);
            if(partner>=0) ui.Words(name,140,83,175,45,22,Sun);
            else {
                ui.Words("다음",134,83,59,45,17,Slate);
                ui.Words(name,193,83,124,45,23,gold?Sun:White);
            }
            ui.Box(26,129,294*left,5,band,2);
        }
    }
}
