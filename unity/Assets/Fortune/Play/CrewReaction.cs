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
        // A finisher can be an enemy's own mistake. Read the visible team
        // health, not the side that swung. No reaction during the hit pause.
        void ReactToFinish(HitBeat beat)
        {
            if(!beat.Finisher || !beat.Landed || beat.Motion<=0 || ShowingHistory) return;
            bool won=beat.Team>0 && beat.Enemy==0;
            // After the street shot the crew run towards the next stop.
            if(Street && won && game.Age>13 && feedback>0) return;
            var hit=beat.Hit;
            var turn=game.Turn;
            for(int i=0;i<game.Count;i++) {
                if(i==hit.To && beat.Damaging || turn?.Kind==Surprise.Mask && turn.Star==i) continue;
                bool lead=i==hit.From || i==hit.Partner;
                int hero=game.Players[i].Hero;
                // Keep a complete follow-through. The onlookers have already
                // reacted by the time the partners lower their props.
                float start=lead?6.1f:1.1f+((i+game.Count-1-hit.To)%game.Count)*.65f;
                float age=beat.Motion-start;
                ref var f=ref cast[i];
                if(age<0) {
                    if(!lead && f.Pose==0 && feedback>0) {
                        f.Tilt+=(f.Left?-1:1)*Hop(beat.Motion/start)*7*StyleAmount;
                        PlantFoot(ref f,hero);
                    }
                    continue;
                }
                strokes[i]=-1;
                f.Step=0;
                f.Pose=won?PoseFrame.Cheer:PoseFrame.Dismay;
                float dx=Body(hit.To).Ground.x-f.Ground.x;
                if(Mathf.Abs(dx)>52) f.Left=dx<0;
                float side=f.Left?-1:1,style=StyleAmount;
                f.Lift=f.Tilt=0;
                if(won) {
                    if(hero==1) {
                        // The drummer tucks her knees at the apex and lands
                        // with her arms open. Never leave that pose floating.
                        float t=age/(lead?4.2f:6.2f);
                        if(t>=1 || feedback==0) f.Pose=5;
                        else f.Lift=Hop(t)*f.Size*.26f*style;
                        f.Tilt=side*style*(Hop(t)*7-Hop((t-1)*3)*4);
                    } else if(hero==2) {
                        f.Lift=f.Size*.12f*Hop(age/3.9f)*style;
                        f.Tilt=side*style*(-6*Hop(age/4)+3*Hop((age-4)/2.3f));
                    } else {
                        float t=age/(hero==0?3.4f:5.5f);
                        f.Tilt=side*style*(hero==0?6:3)*Hop(t);
                    }
                } else {
                    float slump=hero==0?5:hero==1?-6:hero==2?4:-8;
                    f.Tilt=side*style*slump*Hop(age/5);
                }
                PlantFoot(ref f,hero);
            }
        }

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
            f.Step=0;
            f.Pose=h.To<0?PoseFrame.Dismay:PoseFrame.Flub;
            f.Lift=0;
            strokes[h.From]=-1;
            f.Tilt=(f.Left?-1:1)*lean*.64f;
            PlantFoot(ref f,game.Players[h.From].Hero);
        }

        // A short response fits before even the next fast wind-up. Don't
        // replace a step, hand-off, costume, victory or a read-only inspection.
        void ReceiveCandy(ref Figure f,HitBeat beat)
        {
            int seat=beat.Hit.To;
            var t=game.Turn;
            float age=beat.Age;
            if(feedback==0 || ShowingHistory || game.Picking || beat.Finisher ||
                f.Pose!=0 || age>=5.4f || t?.Kind==Surprise.Mask && t.Star==seat) return;
            var person=game.Players[seat];
            if(t?.Step==TurnStep.Landing &&
                (person.X!=person.StartX || person.Y!=person.StartY)) return;
            int hero=person.Hero;
            float lift=0,lean;
            f.Pose=PoseFrame.Cheer;
            f.Step=0;
            strokes[seat]=-1;
            if(hero==0) {
                // Mallet up, both soles on the floor.
                lean=-9*Hop(age/3.8f)+4*Hop((age-3.8f)/1.6f);
            } else if(hero==1) {
                // Tuck the knees only between take-off and landing.
                float jump=(age-.65f)/3.8f;
                if(jump<=0 || jump>=1) f.Pose=PoseFrame.Brace;
                lift=.22f*Hop(jump);
                lean=7*Hop(jump)-4*Hop((age-4.45f)/.95f);
            } else if(hero==2) {
                lift=.10f*Hop(age/3.4f);
                lean=-8*Hop(age/3.4f)+4*Hop((age-3.4f)/2);
            } else {
                // A small double nod with folded arms.
                lean=5*Hop(age/3.2f)+2*Hop((age-3.2f)/2.2f);
            }
            f.Lift+=f.Size*lift*StyleAmount;
            f.Tilt=(f.Left?-1:1)*lean*StyleAmount;
            PlantFoot(ref f,hero);
#if FESTIVAL_PROBE
            candyRecipient=seat;
#endif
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
