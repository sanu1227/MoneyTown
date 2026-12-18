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
            if(!Replay && (beat.Hit==null || beat.Landed)) {
                var s=game;
                var lead=Body(s.Actor);
                int hue=s.Double?Sun:s.Healing?0x75ff88:s.Actor<0?0xff6530:Colors[s.Players[s.Actor].Hero];
                float t=1-Mathf.Clamp01(wind/Technique.Windup(s.Cause,s.Spotlight,s.Cue));
                float r=lead.Size*(1.25f-.25f*t);
                var at=lead.Ground;
                float opacity=.60f+.37f*t;
                ui.Oval(at.x,at.y,r,r*.29f,Ink,8,opacity);
                ui.Oval(at.x,at.y,r,r*.29f,hue,4,opacity);
                if(s.Cue!=SealCue.None) FreeSeal(at,lead.Size,t,s.Cue==SealCue.Twin?Aqua:Chili);
                if(s.Cause==Technique.Pouch) {
                    float side=at.x>800?-1:1;
                    float bounce=feedback>0?Hop(t):.5f;
                    DrawPouch(lead.Chest+new Vector2(side*lead.Size*.53f,-10-25*bounce),.86f+.16f*bounce);
                }
                if(s.Partner>=0) BindPair(lead,Body(s.Partner),t,hue);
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
                    float charge=Smooth(1-wind/Technique.Windup(s.Cause,s.Spotlight));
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

        // The strand joins the two attackers' shoes. It never previews the result's destination.
        void BindPair(Figure a,Figure b,float t,int hue)
        {
            float r=b.Size*(1.25f-.25f*t);
            var end=b.Ground;
            ui.Oval(end.x,end.y,r,r*.29f,Ink,8);
            ui.Oval(end.x,end.y,r,r*.29f,hue,4);
            var start=a.Ground;
            float bend=Mathf.Min(102,Vector2.Distance(start,end)*.18f);
            if(start.y+end.y>1120) bend=-bend;
            var mid=(start+end)*.5f+Vector2.up*bend;
            float alpha=.45f+.51f*Smooth(t*3);
            ui.Stroke(start,mid,end,12,Ink,alpha);
            ui.Stroke(start,mid,end,7,Sun,alpha);
            ui.Stroke(start,mid,end,2,Milk,alpha);
            if(feedback==0) return;
            for(int i=0;i<2;i++) {
                int color=Colors[game.Players[i==0?game.Actor:game.Partner].Hero];
                var at=i==0?start:end;
                float width=(i==0?a.Size:b.Size)*.58f;
                float swell=Hop(t)*feedback*.5f;
                for(int k=0;k<5;k++) {
                    float angle=k*2*Mathf.PI/5+t*3;
                    Vector2 p=at+new Vector2(Mathf.Cos(angle)*width,Mathf.Sin(angle)*width*.24f);
                    Vector2 q=p+new Vector2(9*Mathf.Cos(angle),-(57+k%3*17)*swell);
                    ui.Stroke(p,(p+q)*.5f+Vector2.right*8,q,11,Ink,alpha);
                    ui.Stroke(p,(p+q)*.5f+Vector2.right*8,q,7,Sun,alpha);
                }
                for(int k=0;k<3;k++) {
                    float u=Mathf.Repeat(2*t+.33f*k,1);
                    Vector2 pos=Vector2.Lerp(at,i==0?end:start,u)+Vector2.up*(.5f*bend*Hop(u));
                    float size=9+10*Hop(u);
                    ui.Box(pos.x-size*.5f,pos.y-size*.5f,size,size,Ink,0,alpha,45);
                    ui.Box(pos.x-size*.33f,pos.y-size*.33f,size*.66f,size*.66f,color,0,alpha,45);
                }
            }
        }

        void ChargeBoss(Vector2 at,float t)
        {
            if(game.Cause==Technique.Coin) {
                // Flip a blank brass coin. The two faces remain indistinguishable in flight.
                float lift=Hop(t),y=at.y-158-115*lift,x=at.x-34+68*t;
                float width=14+59*Mathf.Abs(Mathf.Cos(t*10.5f));
                ui.Oval(x,y,width+8,82,Ink);
                ui.Oval(x,y,width,74,0xe87f18);
                ui.Oval(x+2,y-3,width*.88f,68,Sun);
                ui.Oval(x+2,y-3,width*.69f,57,0xbf6118,3);
                ui.Box(x-width*.13f,y-14,width*.30f,22,Ink,0,1,16);
                for(int i=-1;i<=1;i+=2) {
                    var edge=new Vector2(x+i*49,y+2);
                    ui.Line(edge,edge+new Vector2(8*i,56*lift),5,Milk,lift);
                    ui.Line(edge+new Vector2(8*i,20),edge+new Vector2(18*i,90*lift),3,Sun,lift);
                }
            } else if(game.Stage==0) {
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
                    bool encore=game.Cause==Technique.Echo;
                    ui.Oval(at.x,at.y,w,w*.35f,0x472365,8,t*.70f);
                    ui.Oval(at.x,at.y,w,w*.35f,encore?0xfb5873:0xffcf59,4,t);
                }
                if(game.Cause==Technique.Drum || game.Cause==Technique.Echo) {
                    float side=game.Cause==Technique.Drum?-1:1;
                    for(int i=0;i<4;i++) {
                        var p=at+new Vector2(side*86,-134);
                        var d=new Vector2(side*Mathf.Cos(.65f*i),-Mathf.Sin(.65f*i));
                        ui.Line(p+d*31,p+d*(58+47*t),10,Ink,t);
                        ui.Line(p+d*31,p+d*(53+47*t),5,Sun,t);
                    }
                }
            } else {
                if(game.Cause==Technique.Bite) for(int i=0;i<6;i++) {
                    float a=i*Mathf.PI/3+t*1.6f;
                    var pos=at+new Vector2(Mathf.Cos(a)*(211-45*t),Mathf.Sin(a)*119-121);
                    float size=28+12*t;
                    ui.Art("Broadcast",1,pos.x-size/2,pos.y-size/2,size,size,false,t,t*90+i*38);
                }
                for(int k=-1;k<=1;k++) {
                    var p=at+new Vector2(24*k,-80);
                    ui.Stroke(p+new Vector2(156,-137*t),p+new Vector2(160,-36),p+new Vector2(149,27),12,Ink,t);
                    ui.Stroke(p+new Vector2(156,-137*t),p+new Vector2(160,-36),p+new Vector2(149,27),7,Sun,t);
                }
            }
        }

        // A partial reveal. Target and actual change remain unknown until contact.
        // Highlight the seal owner, never the random destination.
        void FreeSeal(Vector2 at,float size,float t,int dye)
        {
            float rise=feedback>0?Smooth(t*2):1;
            float d=size*(1.45f+.24f*rise);
            ui.Oval(at.x,at.y,d,d*.32f,Ink,12,.84f);
            ui.Oval(at.x,at.y,d,d*.32f,dye,8);
            ui.Oval(at.x,at.y,d-12,d*.32f-7,Sun,3);
            for(int i=0;i<8;i++) {
                float a=(i+.5f)*Mathf.PI/4;
                var point=at+new Vector2(Mathf.Cos(a),.32f*Mathf.Sin(a))*(d*.5f);
                ui.Box(point.x-6,point.y-6,12,12,Ink,0,1,45);
                ui.Box(point.x-4,point.y-4,8,8,Sun,0,1,45);
            }
        }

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
            var cue=flying?beat.Hit.Cue:s.Cue;
            bool opening=cue!=SealCue.None;
            int band=gold || cause==Technique.Opener || cause==Technique.Pouch?Sun:heal?0x85ffab:0xff6371;
            string name=cause==Technique.Overtime?"끝장":partner>=0?Pair(actor,partner):NameOf(actor);
            string action=cause==Technique.Overtime?"추첨":(heal?"회복":"공격")+(gold?"  ×2":cause==Technique.Opener?"  ×3":"");
            if(cause==Technique.Echo) action="뒷북";
            if(cause==Technique.Bloom) action="꽃 회복";
            if(cause==Technique.Pouch) action="복주머니";
            float length=Technique.Windup(cause,s.Spotlight,cue);
            float left=flying?0:Mathf.Clamp01(wind/length);
            ui.Box(22,83,306,52,Ink,11);
            ui.Box(24,85,114,44,band,9);
            ui.Words(action,30,83,100,45,21,Ink);
            if(partner>=0) ui.Words(name,140,83,175,45,22,Sun);
            else {
                ui.Words(opening?"도장":"다음",134,83,59,45,17,opening?Sun:Slate);
                ui.Words(name,193,83,124,45,23,gold || opening?Sun:White);
            }
            ui.Box(26,129,294*left,5,band,2);
        }
    }
}
