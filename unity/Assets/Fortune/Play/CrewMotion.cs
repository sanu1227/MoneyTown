using UnityEngine;

namespace Sillyeok
{
    public sealed partial class FestivalGame
    {
        // Positions in the shipped art, before atlas trimming. The two points
        // along the soles let the weight pass from one shoe to the other.
        // A side kick balances on one foot. Its raised shoe is the emitter.
        readonly struct Registration
        {
            public readonly Vector2 Back,Front,Tip;
            public Registration(int back,int floor,int front,int toe,int x,int y)
            { Back=new Vector2(back,floor); Front=new Vector2(front,toe); Tip=new Vector2(x,y); }
        }

        // Rows follow the crew. Within a row: rest, preparation, impact, finish.
        static readonly Registration[,] PoseLandmarks={
            { new Registration(116,604,486,600,518,179), new Registration(100,609,556,605,293,105),
              new Registration(108,1227,504,1222,525,753), new Registration(53,582,416,588,571,537) },
            { new Registration(180,621,481,612,486,341), new Registration(702,609,1130,606,1156,400),
              new Registration(161,1244,374,1137,495,804), new Registration(774,591,1137,601,1164,346) },
            { new Registration(145,591,475,591,482,199), new Registration(80,1229,547,1224,119,815),
              new Registration(190,1220,479,1013,481,770), new Registration(54,1191,391,1202,521,1047) },
            { new Registration(123,615,500,608,174,582), new Registration(792,1235,1027,1106,1068,1030),
              new Registration(136,1241,553,912,576,810), new Registration(698,1191,1168,1196,1194,1082) }
        };

        // A raised foot can be several hundred pixels higher than its
        // partner. Keep both points for the landing and the sideways lean.
        static readonly Registration[,] ReactionLandmarks={
            { new Registration(161,608,482,606,205,102), new Registration(195,615,370,615,488,541),
              new Registration(195,624,536,621,84,496), new Registration(129,630,550,635,410,580) },
            { new Registration(753,464,1069,533,1093,133), new Registration(826,617,916,615,996,518),
              new Registration(845,628,1085,625,911,321), new Registration(720,625,1130,626,874,423) },
            { new Registration(143,1110,334,1236,307,857), new Registration(214,1243,470,1240,442,904),
              new Registration(210,1239,495,1234,373,877), new Registration(133,1214,487,1210,334,991) },
            { new Registration(777,1236,969,1232,1047,1135), new Registration(756,1242,1087,1244,1102,1192),
              new Registration(800,1240,1080,1236,1106,1204), new Registration(666,1210,1130,1209,1160,1184) }
        };

        static readonly Registration[,] StrokeLandmarks={
            { new Registration(70,611,431,618,517,78),new Registration(106,493,400,498,490,332),
              new Registration(160,615,505,605,506,370) },
            { new Registration(686,614,997,557,1155,196),new Registration(728,451,1043,508,1120,328),
              new Registration(819,616,1069,611,1026,405) },
            { new Registration(95,1241,500,1246,221,686),new Registration(117,1086,413,1120,466,862),
              new Registration(278,1238,517,1232,434,934) },
            { new Registration(767,1139,1179,889,1214,833),new Registration(750,1084,1100,1023,1155,904),
              new Registration(812,1238,1118,1232,1147,1189) }
        };

        static Registration Marks(int hero,int pose) => pose>=PoseFrame.Drive && pose<=PoseFrame.Crumple?
            StrokeLandmarks[hero,pose-PoseFrame.Drive]:pose>=PoseFrame.Cheer && pose<=PoseFrame.Brace?
            ReactionLandmarks[hero,pose-PoseFrame.Cheer]:PoseLandmarks[hero,pose==4?1:pose==2?2:pose==5?3:0];

        // Board.Actor trims each drawing independently, then rotates around
        // its centre. Convert a point on that drawing back to the stage.
        readonly struct PoseMap
        {
            readonly float midX,midY,scale,xAxis,sine,cosine,heel;

            public PoseMap(Figure f,int hero) : this(f,
                PoseFrame.At(PoseFrame.CrewSheet(hero,f.Drawing),PoseFrame.CrewCell(hero,f.Drawing)),
                PoseFrame.CrewFlip(hero,f.Drawing,f.Left),f.PrintSize(hero)) {}

            public PoseMap(Figure f,PoseFrame crop,bool flip,float printSize)
            {
                midX=(crop.Left+crop.Right)*.5f;
                midY=(crop.Top+crop.Bottom)*.5f;
                heel=midY-crop.Ground;
                scale=printSize/PoseFrame.Cell;
                xAxis=flip?-1:1;
                sine=Mathf.Sin(f.Tilt*Mathf.Deg2Rad);
                cosine=Mathf.Cos(f.Tilt*Mathf.Deg2Rad);
            }

            public Vector2 Offset(Vector2 pixel)
            {
                float x=(pixel.x-midX)*xAxis,y=pixel.y-midY;
                return scale*new Vector2(x*cosine+y*sine,heel+y*cosine-x*sine);
            }

#if FESTIVAL_PROBE
            public Vector2 Pixel(Vector2 offset)
            {
                float dx=offset.x/scale,dy=offset.y/scale-heel;
                return new Vector2(midX+xAxis*(dx*cosine-dy*sine),midY+dy*cosine+dx*sine);
            }
#endif
            public float FlatX(Vector2 pixel) => (pixel.x-midX)*xAxis*scale;
        }

        static void PlantFoot(ref Figure f,int hero)
        {
            if(Mathf.Abs(f.Tilt)<.001f) return;
            var marker=Marks(hero,f.Drawing);
            var map=new PoseMap(f,hero);
            var back=map.Offset(marker.Back);
            var front=map.Offset(marker.Front);
            // Holding the lowest sole fixed keeps a weight shift from
            // sliding the character over the floor. Lift is additional flight.
            bool rear=back.y>=front.y;
            var contact=rear?back:front;
            f.Ground.x+=map.FlatX(rear?marker.Back:marker.Front)-contact.x;
            f.Lift+=contact.y;
        }

        static Vector2 WeaponPoint(Figure f,int hero)
        {
            var map=new PoseMap(f,hero);
            return f.Ground-Vector2.up*f.Lift+map.Offset(Marks(hero,f.Drawing).Tip);
        }

        Vector2 StrikeOrigin(int seat,Vector2 aim,HitBeat beat)
        {
            var a=Body(seat);
            Vector2 origin=a.Chest;
            if(beat.Damaging && seat>=0 && (a.Pose==2 || a.Pose==5) &&
                !(game.Turn?.Kind==Surprise.Mask && game.Turn.Star==seat)) {
                Vector2 tip=WeaponPoint(a,game.Players[seat].Hero);
                // For point-blank hits a long weapon can extend beyond the
                // other player. Never send a trail back through their face.
                if(Vector2.Dot(aim-origin,aim-tip)>0) return tip;
            }
            return origin+Vector2.ClampMagnitude(aim-origin,a.Size*.29f);
        }

        // Anticipation is visible before any target has been revealed. The
        // elbow of the drummer and the raised knee lead the next pose.
        static float BraceAngle(int hero,int verb)
        {
            float angle=hero==0?8:hero==1?4:hero==2?7:-4;
            return verb==7?angle-8:verb==8?angle+6:angle;
        }

        float StyleAmount => feedback==2?1:feedback==1?.43f:0;

        // Same instant of contact and same landing deadline for every actor.
        // Personalise the flight and counter-lean between those two instants.
        static void CrewRecoil(int hero,HitBeat beat,float style,ref float lift,ref float lean)
        {
            float flight=beat.RecoilLift,step=beat.Motion/beat.Footfall;
            float height,turn,brace;
            switch(hero) {
                case 0: // Keep the weight of the mallet low and plant it hard.
                    height=33; turn=-7; brace=-6;
                    break;
                case 1: // The drum hand leads up. Pull it back before landing.
                    height=59; turn=9-20*step; brace=3;
                    break;
                case 2: // Bring the tub upright, then tuck it into both arms.
                    height=49; turn=3-16*step; brace=-2;
                    break;
                default: // Lead with the heel, then catch the slide on one hand.
                    height=41; turn=13-9*step; brace=-8;
                    break;
            }
            lift=Mathf.Lerp(lift,height,style);
            lean+=style*(flight*turn+beat.Settle*brace);
        }

        static float BraceStep(int hero,int verb) =>
            (hero==0?17:hero==1?10:hero==2?14:9)+(verb==7?18:0);

        // Feet stay planted through the last contact, even on a long dash.
        // Farther actors leave first. A tiny correction is just a weight shift.
        float HomeTravel(Fighter f,float elapsed)
        {
            // With motion off, cut to the new formation when the hand opens,
            // never while the last attack is still in flight.
            if(feedback==0) return 0;
            float dx=f.X-f.StartX,dy=f.Y-f.StartY;
            float stride=Mathf.Sqrt(dx*dx+dy*dy);
            float leave=HitBeat.Flight+.25f+.26f*f.Hero+1.35f*(1-Mathf.Clamp01(stride/191));
            return Smooth((elapsed-leave)/(TurnTable.Landing-1-leave));
        }

#if FESTIVAL_PROBE
        bool straightReturns;
#endif
        // Each returning pair uses the same side of its relative path for
        // the whole crossing. Choosing from the current feet would reverse
        // the bend midway through a pass.
        Vector2 ReturnBend(int seat,float t)
        {
            if(t<=0 || t>=1) return default;
#if FESTIVAL_PROBE
            if(straightReturns) return default;
#endif
            var p=game.Players[seat];
            var start=new Vector2(p.StartX,p.StartY);
            var end=new Vector2(p.X,p.Y);
            float stride=Vector2.Distance(start,end);
            if(stride<43) return default;
            // Leave approximately one sprite width between passing players.
            float room=Street?143:164;
            Vector2 bend=default;
            for(int j=0;j<game.Count;j++) {
                if(seat==j) continue;
                var other=game.Players[j];
                var from=start-new Vector2(other.StartX,other.StartY);
                var to=end-new Vector2(other.X,other.Y);
                var track=to-from;
                float sq=track.sqrMagnitude;
                if(sq<900) continue;
                float closest=-Vector2.Dot(from,track)/sq;
                if(closest<=0 || closest>=1) continue;
                var normal=Behind(track)/Mathf.Sqrt(sq);
                float side=Vector2.Dot(from,normal);
                if(Mathf.Abs(side)>=room) continue;
                // Both normals already point in opposite directions. On an
                // exact crossover both walkers bend to their own right.
                if(side<0) normal=-normal;
                float walking=Mathf.Clamp01((new Vector2(other.X-other.StartX,other.Y-other.StartY).magnitude-43)/65);
                float gap=room-Mathf.Abs(side);
                bend+=normal*gap*(1-.5f*walking);
            }
            return Vector2.ClampMagnitude(bend*1.5f,Mathf.Min(94,stride*.62f))*Hop(t);
        }

        void HeadHome(ref Figure actor,Fighter person,float travel)
        {
            if(travel<=0 || travel>=1) return;
            float dx=person.X-person.StartX,dy=person.Y-person.StartY;
            float distance=Mathf.Sqrt(dx*dx+dy*dy);
            if(distance<1) return;
            int hero=person.Hero;
            float weight=StyleAmount*Hop(travel);
            if(distance<43) {
                actor.Tilt=-Mathf.Sign(dx)*4*weight;
                PlantFoot(ref actor,hero);
                return;
            }
            bool dash=distance>192;
            float hop=dash?Hop(travel<.5f?travel*2:travel*2-1):Hop(travel);
            float side=dx<0?-1:1;
            if(travel>.87f) {
                // Return to the fighting stance before the card tray rises.
                actor.Tilt=side*4*weight;
                PlantFoot(ref actor,hero);
                return;
            }
            actor.Pose=1;
            if(Mathf.Abs(dx)>20) actor.Left=side<0;
            float height=hero==0?8:hero==1?19:hero==2?13:10;
            actor.Lift=hop*Mathf.Min(1,distance/120)*height*StyleAmount;
            actor.Tilt=side*((hero==3?-11:-6)*weight+2*hop*StyleAmount);
        }

        void RestingCrew(int myCard)
        {
            // Waiting for friends should feel alive without four portraits
            // rocking together. One gentle weight shift at a time.
            float elapsed=Clock-pickingAt;
            if(elapsed<.40f) return;
            for(int i=0;i<game.Count;i++) {
                ref var f=ref cast[i];
                if(f.Pose!=0 || i==me && myCard>=0) continue;
                int hero=game.Players[i].Hero;
                float u=Mathf.Repeat(elapsed-.4f+hero*.96f,3.84f)/.86f;
                if(u>=1) continue;
                float pulse=Hop(u);
                f.Tilt=(f.Left?-1:1)*pulse*pulse*(hero==0?2.1f:hero==1?-1.9f:hero==2?3:-2.6f);
                PlantFoot(ref f,hero);
            }
        }

        // On a long call the spring is still drawing back. The second
        // performer follows the first by a step, then both launch together.
        // Leave short gaps to the existing swing, never steal a previous hit.
        void SettleSpring(HitBeat beat,float wind)
        {
            if(feedback!=2 || !visibleTurn.Preparing || !WindingSpring || game.Actor<0 || ShowingHistory ||
                wind<=4.5f || wind>=20 || (Street && Trip.Mounted(game))) return;
            float start=20;
            if(beat.Hit!=null && beat.Hit.At>=game.Turn.At)
                start=Mathf.Min(start,wind+beat.Age-HitBeat.CaptionTicks);
            if(start<12 || wind>=start) return;
            SetFeet(game.Actor,wind,start);
            if(game.Partner>=0) SetFeet(game.Partner,wind,start-1.6f);
        }

        void SetFeet(int seat,float wind,float start)
        {
            ref var f=ref cast[seat];
            if(f.Pose!=0 || wind>=start) return;
            int hero=game.Players[seat].Hero;
            float side=f.Left?-1:1;
            float t=(start-wind)/(start-4.5f);
            // An intake, low hold, then back onto the striking foot.
            float compress=Smooth(t/.42f)*(1-Smooth((t-.62f)/.38f));
            f.Pose=t<.22f?0:t<.79f?PoseFrame.Brace:4;
            f.Tilt+=side*((hero==0?-5:hero==1?6:hero==2?-7:4)*compress+
                (hero==3?-6:3)*Hop(t/.32f));
            f.Ground.x+=side*(hero==3?13:hero==1?6:-8)*compress;
            PlantFoot(ref f,hero);
        }

        // Before a normal call, plant the back shoe while the weapon is still
        // low. This only uses the announced hands. Never borrow the victim or
        // force of the pending draw, or the preceding player's recovery time.
        void CoilCrew(HitBeat beat,float wind)
        {
            if(feedback!=2 || !visibleTurn.Preparing || game.Actor<0 || game.Streak!=0 ||
                wind<=4.5f || wind>=10 || Replay || ShowingHistory || WindingSpring ||
                game.Cause==Technique.Overtime || (Street && Trip.Mounted(game))) return;
            float span=5.5f;
            if(beat.Hit!=null && beat.Hit.At>=game.Turn.At)
                span=Mathf.Min(span,wind+beat.Age-HitBeat.CaptionTicks-4.5f);
            if(span<2.5f || wind>span+4.5f) return;
            CoilHand(game.Actor,game.Verb,wind,span);
            if(game.Partner>=0) CoilHand(game.Partner,game.PartnerVerb,wind,span*.79f);
        }

        void CoilHand(int seat,int verb,float wind,float span)
        {
            ref var f=ref cast[seat];
            if(f.Pose!=0 || wind>=span+4.5f || verb<5 || verb>8) return;
            int hero=game.Players[seat].Hero;
            float t=1-(wind-4.5f)/span;
            float side=f.Left?-1:1;
            float weight=Smooth(t/.55f)*(1-Smooth((t-.70f)/.30f));
            f.Pose=t<.19f?0:PoseFrame.Brace;
            f.Tilt=side*weight*(hero==0?-11:hero==1?8:hero==2?-9:-13);
            f.Ground.x-=side*weight*(hero==0?14:hero==1?7:hero==2?11:16);
            PlantFoot(ref f,hero);
        }

        void SetSwingDrawing(ref Figure f,int hero,HitBeat beat)
        {
            if(feedback!=2 || ShowingHistory) {
                f.Pose=beat.Age<-.9f?4:beat.Motion<2.4f?2:5;
                return;
            }
            // Wait for actual contact to show a heavy swing. A single
            // drive cel also works for misfires, doubles and capped heals.
            float change=hero==0?1.28f:hero==1?2.1f:hero==2?1.94f:2.55f;
            f.Pose=beat.Age< -1.56f?4:beat.Motion<change?2:5;
            if(f.Pose==2) f.Stroke=!beat.Landed?PoseFrame.Drive:beat.Heavy?PoseFrame.Smash:0;
        }

        // Catch the weight on the return step. Let a new action, a stumble
        // or the move home take over immediately, even on a fast chain.
        void CatchStrike(int seat,HitBeat beat)
        {
            if(feedback!=2 || ShowingHistory || seat<0 || !beat.Heavy || beat.Hit.To==seat ||
                beat.Motion<6.1f || beat.Motion>=9.4f || beat.Hit.Cause==Technique.Overtime ||
                game.Turn?.Step==TurnStep.Landing || game.Picking) return;
            ref var f=ref cast[seat];
            if(f.Pose!=0 || (f.Step>=1 && f.Step<=4) ||
                visibleTurn.Preparing && (game.Actor==seat || game.Partner==seat)) return;
            int hero=game.Players[seat].Hero;
            float length=hero==0?3.23f:hero==1?2.35f:hero==2?2.67f:3.04f;
            float t=(beat.Motion-6.1f)/length;
            if(t>=1) return;
            float side=f.Left?-1:1;
            // Two hands on the hammer, one hand to ground, catch the tub,
            // and a low runner's start after the extended kick.
            float load=Hop(t);
            f.Pose=PoseFrame.Brace;
            f.Ground.x+=side*load*(hero==0?7:hero==1?-5:hero==2?6:12);
            f.Tilt=side*((hero==0?-8:hero==1?7:hero==2?-5:-9)*load+3*Hop((t-.46f)/.54f));
            PlantFoot(ref f,hero);
        }

        void Brace(ref Figure f,int hero,int verb,float t)
        {
            float side=f.Left?-1:1;
            f.Pose=4;
            f.Lift=verb==8?58*t:0;
            f.Ground.x-=side*t*BraceStep(hero,verb);
            f.Tilt=side*BraceAngle(hero,verb)*t*StyleAmount;
            if(feedback==2) {
                // Overshoot, then lock the wind-up on the same frame on
                // both sides of the room snapshot, even for a self-hit.
                float load=Hop(t);
                f.Tilt+=side*load*(hero==0?12:hero==1?-9:hero==2?12:8);
                if(verb==8) f.Lift+=25*load;
            }
            PlantFoot(ref f,hero);
        }

        // Two measured arcs: the weight going into the hit and the smaller
        // counter-movement to collect the weapon. Throw only after release.
        static void FullSwing(int hero,int verb,HitBeat beat,ref float angle,ref float air)
        {
            float p=beat.FlightProgress,m=beat.Motion;
            float through=p*(1-Smooth(m/3.45f));
            float load=Hop(p);
            float rebound=Hop((m-2.62f)/3.48f);
            float weight=beat.Landed && beat.Heavy?1:.78f;
            switch(hero) {
                case 0:
                    // The lifted mallet goes over the crown, then strikes
                    // low. Let the hands pull the body off the front shoe.
                    angle+=12*load-8*through-15*weight*Hop(m/2.93f)+6*rebound;
                    air+=12*load;
                    break;
                case 1:
                    // Snap the drum back, catch the returning stick on a hop.
                    angle+=9*through-14*weight*Hop(m/3.68f)+5*rebound;
                    air+=18*Hop((HitBeat.Flight+m)/5.65f)+12*rebound;
                    break;
                case 2:
                    // The bucket flies out, pulls the shoulder and swings
                    // back. Keep the landing low enough to catch the cup.
                    angle+=10*load-16*through+13*weight*Hop(m/2.48f)-8*rebound;
                    air+=8*load+12*weight*Hop(m/2.7f);
                    break;
                default:
                    // A high kick lands on the palm with the heel extended.
                    angle+=13*through-14*weight*Hop((m-1.34f)/3.72f)+5*rebound;
                    air+=17*Hop((HitBeat.Flight+m)/4.35f);
                    break;
            }
            if(verb==8) air*=1-p;
            else if(verb==7) angle-=7*load;
        }

        // Motion is measured from contact, excluding the hit pause. Each
        // performer has a different route back to rest. No clip owns the clock.
        void StrikePose(ref Figure f,int hero,int verb,HitBeat beat,bool support,float regret)
        {
            float side=f.Left?-1:1;
            float p=beat.FlightProgress,m=beat.Motion;
            float release=Smooth((m-1.3f)/4.8f);
            float hit=p*(1-release);
            float follow=Hop((m-1.4f)/4.7f);
            float flight=HitBeat.Flight+m;
            float strength=StyleAmount*(beat.Damaging?1:.59f)*(support?.77f:1);
            float angle=0;
            float air=0;
            switch(hero) {
                case 0: // Both feet plant as the mallet comes down.
                    angle-=4*hit+5*follow;
                    air=Hop(p)*10;
                    break;
                case 1: // One high beat, then a short skipping step.
                    angle+=6*hit-10*follow;
                    air=31*Hop(flight/5.65f)+6*Hop((m-3.65f)/2.45f);
                    break;
                case 2: // Throw from the rear foot, recoil and lean into the catch.
                    angle+=8*hit-13*follow;
                    air=7*Hop(p)+5*Hop(m/2.7f);
                    break;
                default: // Snap the kick, then sink into the floor slide.
                    angle+=9*hit-10*follow;
                    air=22*Hop(flight/4.35f);
                    break;
            }
            if(!support && CounterKick(beat.Hit)) {
                // Catch on the back foot, kick through at contact and leave
                // a short hop as the wristband springs back into shape.
                float snap=p*(1-Smooth(m/3.6f));
                air+=14*snap;
                angle+=6*snap-4*Hop((m-1)/4.5f);
            }
            if(verb==7) angle-=6*hit;
            if(verb==8) {
                air*=1-p;
                f.Lift=58*(1-p);
                angle-=4*hit;
            } else if(verb==6) {
                f.Lift=36*Hop(flight/6.4f);
                angle+=5*hit;
            } else f.Lift=0;
            if(feedback==2) {
                FullSwing(hero,verb,beat,ref angle,ref air);
                if(verb==8) f.Lift+=16*Hop(p);
            }
            f.Lift+=air*strength;
            // The wind-up cannot know who will get hurt. Ease down from the
            // same starting angle on an assist, a heal and a full strike.
            float held=BraceAngle(hero,verb)*(1-p)*StyleAmount;
            f.Tilt=side*(held+angle*strength+regret);
            PlantFoot(ref f,hero);
        }
    }
}
