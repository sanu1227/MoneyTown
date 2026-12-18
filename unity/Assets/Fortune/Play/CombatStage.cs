using UnityEngine;
using static Sillyeok.Board;

namespace Sillyeok
{
    public sealed partial class FestivalGame
    {
        const int BossSlot=4;
        struct Figure
        {
            public Vector2 Ground;
            public float Size,Lift,Tilt;
            public int Pose,Tint;
            public bool Left;
            public Vector2 Chest => Ground-new Vector2(0,Size*.43f+Lift);
        }
        readonly Figure[] cast=new Figure[5];
        readonly float[] strokes=new float[4];
        ref Figure Body(int seat) => ref cast[seat<0?BossSlot:seat];
        static bool IsSwing(int verb) => verb==5 || verb==7 || verb==8;
        static float Smooth(float t) => Mathf.SmoothStep(0,1,Mathf.Clamp01(t));
        static float Hop(float t) => 4*Mathf.Clamp01(t)*(1-Mathf.Clamp01(t));
        static Vector2 Behind(Vector2 p) => new Vector2(-p.y,p.x);

        // The server supplies the player's landing point. Poses and contact offsets live only here.
        void StageCast(HitBeat beat,float tick,float wind)
        {
            var s=game;
            var hit=beat.Hit;
            cast[BossSlot]=new Figure {
                Ground=new Vector2(OpponentX,OpponentY),Size=s.Stage==2?504:s.Stage==1?353:340,
                Lift=3*Mathf.Sin(tick*.21f),Left=true,Tint=White
            };
            for(int i=0;i<s.Count;i++) {
                var f=s.Players[i];
                ref var actor=ref cast[i];
                float elapsed=beat.Recap?20:Mathf.Max(0,tick-f.MoveAt);
                if(hit!=null && (hit.From==i || hit.To==i) && beat.Landed) {
                    float caught=Mathf.Min(beat.Freeze,beat.Age)*(1-Smooth(beat.Motion/6));
                    elapsed=Mathf.Max(0,elapsed-caught);
                }
                float action=elapsed;
                int verb=f.Verb;
                // Give the local hand a swing immediately, even before the relay echoes the new position.
                if(!beat.Recap && network && i==me && (Clock-lastInput)<.42f) {
                    verb=localVerb;
                    action=(Clock-lastInput)*Frame.Rate;
                }
                var ground=Vector2.Lerp(new Vector2(f.StartX,f.StartY),new Vector2(f.X,f.Y),Smooth(elapsed/6));
                float size=(f.Y>600?273:225)*(f.Hero==2?.90f:f.Hero==3?1.04f:1);
                actor=new Figure { Ground=ground,Size=size,Tint=White,Left=f.X>800 };
                strokes[i]=-1;
                if(IsSwing(verb) && action<6.5f) {
                    float side=actor.Left?-1:1;
                    actor.Pose=action<1.6f?4:action<3.9f?2:5;
                    actor.Ground.x+=side*(-17*Hop(action/2.2f)+38*Hop((action-1.45f)/5));
                    actor.Lift=(f.Hero==3?36:10)*Hop((action-1.2f)/4.9f);
                    strokes[i]=(action-1.3f)/4;
                } else if(elapsed<7) {
                    actor.Pose=1;
                    actor.Lift=Hop(elapsed/7)*(verb==6?54:17);
                    actor.Tilt=verb==6?(actor.Left?12:-12)*Hop(elapsed/7):0;
                }
            }

            if(!Replay && wind<=4.5f && s.Cause!=6) LeanBack(s.Actor,Smooth((4.5f-wind)/3));
            if(beat.Recap && beat.Age<-2) LeanBack(hit.From,Smooth((4+beat.Age)/2));
        }

        void LeanBack(int seat,float t)
        {
            ref var actor=ref Body(seat);
            actor.Ground.x+=(actor.Left?1:-1)*t*(seat<0?27:19);
            actor.Tilt=(actor.Left?-1:1)*5*t;
            if(seat<0) { actor.Lift-=12*t; return; }
            actor.Pose=4;
            strokes[seat]=-1;
        }

        void DrawExchange(HitBeat beat,float tick,float wind)
        {
            var h=beat.Hit;
            StageCast(beat,tick,wind);
            var push=Vector2.right;
            var point=Vector2.zero;
            if(h!=null && beat.Age<16) {
                ref var a=ref Body(h.From);
                ref var b=ref Body(h.To);
                bool same=h.From==h.To;
                push=same?new Vector2(b.Left?1:-1,0):(b.Chest-a.Chest).normalized;
                point=b.Chest;
                if(!same) point-=push*b.Size*(h.To<0?.265f:.34f);
                if(h.To<0 && beat.Damaging) point.y+=b.Size*.065f;
                if(h.To>=0 && beat.Damaging) point.y=b.Ground.y-b.Size*(same?.33f:.35f)-b.Lift;
                if(h.To<0 && !beat.Damaging) point=b.Ground-new Vector2(44,game.Stage==2?341:264);
                if(beat.Age>=-2 && beat.Motion<6.1f && h.Cause!=6 && !(same && beat.Landed)) {
                    float thrust=beat.Thrust;
                    if(Mathf.Abs(push.x)>.23f && !same) a.Left=push.x<0;
                    if(h.From>=0) {
                        int hero=game.Players[h.From].Hero;
                        a.Pose=beat.Age<-.9f?4:beat.Motion<2.4f?2:5;
                        strokes[h.From]=(beat.Motion+1.5f)/5.6f;
                        a.Tilt=0;
                        float reach=hero==0?264:hero==3?222:hero==2?116:66;
                        if(!beat.Damaging) reach=32;
                        float distance=Mathf.Min(reach,Mathf.Max(0,Vector2.Distance(a.Chest,point)-a.Size*.39f));
                        if(!same) {
                            a.Ground.x+=push.x*(distance*thrust-17*(1-beat.FlightProgress));
                            a.Ground.y+=Mathf.Clamp(push.y*distance*.49f,-82,64)*thrust;
                        }
                        a.Lift=(hero==3?51:hero==0?26:13)*thrust;
                    } else {
                        a.Pose=1;
                        a.Left=push.x<0;
                        a.Ground+=new Vector2(push.x*125,push.y*75)*thrust;
                        a.Lift=Hop(beat.FlightProgress)*(game.Stage==1?66:32);
                    }
                }
                if(beat.Landed && beat.Motion<8.2f) {
                    if(beat.Damaging) {
                        b.Pose=3;
                        if(h.To>=0) strokes[h.To]=-1;
                        if(!same && Mathf.Abs(push.x)>.22f) b.Left=push.x>0;
                        float k=beat.Knock*beat.Power;
                        float side=push.x>=0?1:-1;
                        b.Ground.x+=push.x*k*(h.To<0?69:99);
                        b.Ground.y+=push.y*k*28;
                        b.Lift=k*(h.To<0?game.Stage==2?24:38:72);
                        if(h.To<0 && game.Stage==2) b.Size*=1-.068f*k;
                        b.Tilt=-side*k*(h.To<0?9:18);
                        if(beat.Age<beat.Freeze && feedback>0) b.Tint=feedback==2?0xff9380:0xffd9c5;
                    } else if(h.To<0) {
                        b.Pose=4;
                        b.Lift=22*Hop(beat.Age/8.2f);
                    }
                }
            }

            ExchangeSound(beat,wind);
            float shake=beat.Shock*beat.Power*feedback*.5f;
            if(shake>0) {
                float t=beat.Age;
                ui.ArenaOffset=shake*(push*(8*Mathf.Cos(t*5.1f))+Behind(push)*(5*Mathf.Sin(t*4.3f)));
            }
            ui.Art("Festival",-1,-24,-13.5f,1648,927);
            if(beat.Recap) ui.Box(-16,-16,1632,932,Ink,0,.14f);
            if(beat.Finisher && beat.Shock>0) ui.Box(-16,-16,1632,932,Ink,0,.18f*beat.Shock*feedback*.5f);
            KeepInside();
            DrawOpponent(beat);
            // Ground depth first, then the performer so a dash never disappears behind a bystander.
            int attacking=h!=null && beat.Thrust>.06f?h.From:-1;
            for(int layer=0;layer<2;layer++)
                for(int seat=0;seat<game.Count;seat++)
                    if(seat!=attacking && (game.Players[seat].Y>600)==(layer==1)) DrawFighter(seat);
            if(attacking>=0) DrawFighter(attacking);
            if(h!=null && beat.Age<15) DrawStrike(beat,point,push);
        }

        void KeepInside()
        {
            for(int i=0;i<game.Count;i++) {
                ref var f=ref cast[i];
                float edge=f.Size*.49f;
                f.Ground.x=Mathf.Clamp(f.Ground.x,edge+6,1594-edge);
                f.Ground.y=Mathf.Clamp(f.Ground.y,376,761);
                f.Lift=Mathf.Min(f.Lift,f.Ground.y-142-f.Size*.92f);
                spots[i]=f.Ground;
                sizes[i]=f.Size;
                lifts[i]=f.Lift;
            }
        }
        void DrawOpponent(HitBeat beat)
        {
            var f=cast[BossSlot];
            float x=f.Ground.x,y=f.Ground.y;
            int stage=game.Stage;
            string atlas=stage==2?"Tiger":f.Pose==3?"RivalHit":"Rivals";
            int index=stage==2?(f.Pose==3?2:f.Pose==4?3:f.Pose):stage*2+(f.Pose==1 || f.Pose==3 && beat.Heavy?1:0);
            ui.Oval(x,y,f.Size*.88f-f.Lift,62,Ink,0,.21f);
            ui.Actor(atlas,index,x,y,f.Size,!f.Left,f.Lift,f.Tilt,f.Tint);
        }

        void DrawFighter(int i)
        {
            var f=cast[i];
            int hero=game.Players[i].Hero;
            float x=f.Ground.x,y=f.Ground.y,size=f.Size;
            ui.Oval(x,y+4,size*.86f-f.Lift*.7f,39,0x442859,0,.32f);
            ui.Oval(x,y+3,size*.87f,42,Ink,8);
            ui.Oval(x,y+3,size*.86f,40,Colors[hero],5);
            if(i==me) ui.Oval(x,y+3,size*.96f,54,White,4);
            string atlas=f.Pose==4?"Windup":f.Pose==5?"Finish":Roster.Art[hero];
            int index=f.Pose>=4?hero:f.Pose;
            bool mirror=hero==3 && f.Pose==0?!f.Left:f.Left;
            ui.Actor(atlas,index,x,y,size,mirror,f.Lift,f.Tilt,f.Tint);
            if(strokes[i]>=0 && strokes[i]<1) WeaponTrail(f,hero,strokes[i]);
        }
    }
}
