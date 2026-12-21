using UnityEngine;
using static Sillyeok.Board;

namespace Sillyeok
{
    internal enum Slip { Friendly, Self, WrongHeal }

    // One gesture on the culprit after contact. It is drawn only in free
    // space. Names, numbers, reactions sent by friends and faces go first.
    internal readonly partial struct DuoArt
    {
        public void MistakeMark(Slip slip,float t,bool left)
        {
            float side=left?-1:1;
            var c=Vector2.zero;
            if(slip==Slip.Friendly) {
                for(int i=-1;i<=1;i++) {
                    var dir=UnitTurn(new Vector2(side,-.82f).normalized,i*.97f*side);
                    var p=new Vector2(-14*side,8)+dir*(29+7*t)+Vector2.up*(10*t*t);
                    float size=i==0?14:9;
                    DropInk(p,dir,size,0x1172d7,0x47efff);
                }
            } else if(slip==Slip.Self) {
                float a=t*5.32f;
                var u=UnitTurn(Vector2.right,side*.21f);
                InkArc(c,u,33,13,a,5.9f,5,Ink);
                InkArc(c,u,33,13,a,5.9f,2.7f,Milk);
                for(int i=0;i<3;i++) {
                    float yaw=a+i*2.0944f;
                    float depth=Mathf.Sin(yaw);
                    var p=UnitTurn(new Vector2(30*Mathf.Cos(yaw),14*depth),side*.21f);
                    float radius=15+depth*3;
                    Emblem(p,radius+2.5f,Ink);
                    Emblem(p,radius,i==1?Gold:Sun);
                    Glint(p-new Vector2(1,2),6);
                }
            } else {
                float size=31+4*Mathf.Sin(t*6.28f);
                Heart(c,size+4,Ink);
                Heart(c,size,Jam);
                Glint(new Vector2(-13,-12),7);
                Vector2 a=new Vector2(1,-19),b=new Vector2(-7,0),d=new Vector2(7,0),e=new Vector2(-1,31);
                Quad(a,b,c+new Vector2(2,3),c+new Vector2(5,-15),Ink);
                Quad(b,new Vector2(0,8),d,new Vector2(1,-6),Ink);
                Triangle(d,new Vector2(-2,2),e,Ink);
                for(int j=-1;j<=1;j+=2) {
                    var u=new Vector2(j,-1).normalized;
                    var p=u*(44+t*11);
                    Box(p,u,10,3,Ink);
                    Box(p,u,8,1.8f,Milk);
                }
            }
        }
    }

    public sealed partial class FestivalGame
    {
        static Slip SlipType(Impact h) => h.To<0?Slip.WrongHeal:h.From==h.To?Slip.Self:Slip.Friendly;

        // A bad roll is private until the same frame the HP change appears.
        // Never overwrite the victim's knockback or the next wind-up.
        bool ShowSlip(HitBeat beat,float wind)
        {
            var h=beat.Hit;
            return TurnFight && !ShowingHistory && !game.Picking && feedback>0 && beat.Landed &&
                !beat.Finisher && h.Blunder && beat.Motion>2 && beat.Age<10 &&
                (wind>4.5f || game.Actor!=h.From && game.Partner!=h.From);
        }

        static float MissPulse(HitBeat beat) =>
            Smooth((beat.Motion-2)/2.7f)*(1-Smooth((beat.Age-7.2f)/2.8f));

        // The attacker leans away from a teammate, or slumps toward the
        // accidentally healed rival. Both poses pivot around a real heel.
        float RegretLean(HitBeat beat,float wind)
        {
            if(!ShowSlip(beat,wind)) return 0;
            var h=beat.Hit;
            if(h.From==h.To) return 0;
            int hero=game.Players[h.From].Hero;
            float angle=h.To<0?-11:hero==0?9:hero==1?14:hero==2?18:12;
            return angle*StyleAmount*MissPulse(beat);
        }

        void RecoverFromMiss(Impact h,float lean)
        {
            ref var f=ref cast[h.From];
            f.Left=Body(h.To).Chest.x<f.Chest.x;
            f.Step=f.Pose=0;
            f.Tilt=(f.Left?-1:1)*lean;
            PlantFoot(ref f,game.Players[h.From].Hero);
        }

        int slipAt=-1,slipSide;
        void DrawSlip(HitBeat beat,float wind)
        {
#if FESTIVAL_PROBE
            comicSpace=default;
#endif
            if(feedback!=2 || !ShowSlip(beat,wind)) { slipAt=-1; return; }
            var h=beat.Hit;
            int seat=h.From;
            if(balloons[seat].width>0) return;
            float t=(beat.Motion-2)/8;
            float alpha=MissPulse(beat);
            if(alpha<.04f) return;
            var f=cast[seat];
            bool fresh=h.At!=slipAt;
            int side=fresh?(f.Left?1:-1):slipSide;
            float top=f.Ground.y-f.Lift-f.Size*.91f-34;
            float size=Mathf.Clamp(f.Size*.62f,73,93);
            labelSpace.Start(size,size,185);
            for(int i=0;i<(fresh?2:1);i++) {
                int dir=i==0?side:-side;
                float x=f.Ground.x+dir*(.37f*f.Size+size*.56f)-size*.5f;
                labelSpace.Offer(x,top,dir,i*13,reach:15);
                labelSpace.Offer(x,top+23,dir,18+i*13,reach:12);
            }
            if(labelSpace.Cost==float.MaxValue) return;
            slipAt=h.At; slipSide=labelSpace.Kind;
            var space=labelSpace.Best;
            ui.MistakeMark(SlipType(h),space.center,slipSide<0,size*(.64f+.36f*alpha),t,alpha);
#if FESTIVAL_PROBE
            comicSpace=space;
#endif
        }
    }
}
