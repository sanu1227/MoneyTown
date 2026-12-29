using UnityEngine;
using static Sillyeok.Board;

namespace Sillyeok
{
    public sealed partial class FestivalGame
    {
        const int BossSlot=4;
#if FESTIVAL_PROBE
        bool finalBorder,splitTicket;
#endif
        struct Figure
        {
            public Vector2 Ground,Stride;
            public float Size,Lift,Tilt,StepAge,HeelShift,ResponseLean;
            public int Pose,Tint,Step;
            public bool Left;
            // Pose controls depth and reactions. One pose can contain
            // several drawn cels without changing that state.
            public int Stroke;
            public bool Compressed;
            public int Drawing => Pose==2 && Stroke!=0?Stroke:Pose==3 && Compressed?PoseFrame.Crumple:Pose;
            public float PrintSize(int hero) => Size*PoseFrame.PrintScale(hero,Drawing);
            public Vector2 Chest => Ground-new Vector2(0,Size*.43f+Lift);
        }
        readonly Figure[] cast=new Figure[BossSlot+6];
        readonly float[] strokes=new float[4];
        TurnReadout visibleTurn;
        ref Figure Body(int seat) => ref cast[seat<0?BossSlot+contactUnit:seat];
        ref Figure WindingUp(int seat) => ref cast[seat>=0?seat:Street && Trip.Pack.Acting>=0?
            BossSlot+Trip.Pack.Acting:BossSlot+contactUnit];
        static bool IsSwing(int verb) => verb==5 || verb==7 || verb==8;
        static float Smooth(float t) => Mathf.SmoothStep(0,1,Mathf.Clamp01(t));
        static float Hop(float t) => 4*Mathf.Clamp01(t)*(1-Mathf.Clamp01(t));
        static Vector2 Behind(Vector2 p) => new Vector2(-p.y,p.x);

        // The server supplies the player's landing point. Poses and contact offsets live only here.
        void StageCast(HitBeat beat,float tick,float wind)
        {
            var s=game;
            var hit=beat.Hit;
            float poseAt=beat.PoseTick(tick);
            bool foeInvolved=hit!=null && (hit.To<0 || hit.From<0);
            contactUnit=0;
            if(Street) PlacePack(beat,tick);
            else cast[BossSlot]=new Figure {
                Ground=new Vector2(OpponentX,OpponentY),Size=s.Stage==2?318:s.Stage==1?222:214,
                Lift=3*StyleAmount*Mathf.Sin((foeInvolved?poseAt:tick)*.21f),Left=true,Tint=White
            };
            for(int i=0;i<s.Count;i++) {
                var f=s.Players[i];
                ref var actor=ref cast[i];
                bool involved=hit!=null && (hit.To==i || hit.From==i || hit.Partner==i);
                bool thrown=beat.Thrown && involved;
                float elapsed=beat.Recap?20:Mathf.Max(0,(involved?poseAt:tick)-f.MoveAt);
                float action=elapsed;
                int verb=f.Verb;
                // Give the local hand a swing immediately, even before the relay echoes the new position.
                if(!beat.Recap && network && i==me && (Clock-lastInput)<.42f) {
                    verb=localVerb;
                    action=(Clock-lastInput)*Frame.Rate;
                }
                bool moving=verb>=1 && verb<=4 && elapsed<7;
                float travel=moving?Mathf.Lerp(elapsed/7,Smooth(elapsed/7),.35f):Smooth(elapsed/6);
                bool returning=TurnFight && s.Turn.Step==TurnStep.Landing && f.Verb==0;
                if(returning) travel=HomeTravel(f,elapsed);
                var ground=Vector2.Lerp(new Vector2(f.StartX,f.StartY),new Vector2(f.X,f.Y),travel);
                if(returning) ground+=ReturnBend(i,travel);
                if(Street && Trip.Goal==StreetGoal.Waves)
                    ground+=WaveSidestep(i,tick,travel,returning);
                // Perspective follows the rendered feet, never the next destination.
                float depth=Mathf.InverseLerp(Ring.Back,Ring.Front,ground.y);
                float size=Mathf.Lerp(124,166,depth)*(f.Hero==2?.91f:f.Hero==3?1.04f:1);
                if(Street) size*=.84f;
                bool left=moving && f.X!=f.StartX?f.X<f.StartX:ground.x>Ring.Center;
                actor=new Figure { Ground=ground,Size=size,Tint=White,Left=left,Step=verb,StepAge=action };
                strokes[i]=-1;
                if(thrown) continue;
                if(returning) {
                    HeadHome(ref actor,f,travel);
                    continue;
                }
                if(IsSwing(verb) && action<6.5f) {
                    float side=actor.Left?-1:1;
                    actor.Pose=action<1.6f?4:action<3.9f?2:5;
                    float surge=Hop((action-1.45f)/5);
                    actor.Ground.x+=side*(-11*Hop(action/2.2f)+(verb==7?46:25)*surge);
                    actor.Lift=(f.Hero==3?24:7)*Hop((action-1.2f)/4.9f);
                    if(verb==7) actor.Tilt=side*16*Hop((action-1.35f)/3);
                    if(verb==8) {
                        actor.Pose=action<2.4f?4:action<4?2:5;
                        actor.Lift=(f.Hero==3?61:54)*Hop(action/4);
                        actor.Tilt=side*(-16*Hop(action/3.8f)+12*Hop((action-3.3f)/2.8f));
                    }
                    strokes[i]=verb==8?(action-2.1f)/2.4f:(action-1.3f)/4;
                } else if(action<7) {
                    actor.Pose=1;
                    actor.Lift=Hop(action/7)*(verb==6?50:10);
                    actor.Tilt=verb==6?(actor.Left?17:-17)*Hop(action/7):0;
                }
            }

            if(Street) for(int i=0;i<s.Count;i++) RoadFooting(ref cast[i],i);
            if(TurnFight) { MakeRoom(); RehearseTickets(); RespondToTicket(tick); }
            if(TurnFight) {
                SettleSpring(beat,wind);
                CoilCrew(beat,wind);
            }
            if(!Replay && StreetWindup && s.Phase==Phase.Fight && wind<=4.5f && s.Cause!=Technique.Overtime) {
                float t=Smooth((4.5f-wind)/3);
                LeanBack(s.Actor,s.Verb,t);
                if(s.Partner>=0) LeanBack(s.Partner,s.PartnerVerb,t);
            }
            if(beat.Recap && beat.Age<-2 && !(OnNight && IsFareOrScratch(hit))) {
                float t=Smooth((4+beat.Age)/2);
                LeanBack(hit.From,hit.Verb,t);
                if(hit.Partner>=0) LeanBack(hit.Partner,hit.PartnerVerb,t);
            }
        }

        void LeanBack(int seat,int verb,float t)
        {
            ref var actor=ref WindingUp(seat);
            if(seat<0) {
                WindRival(ref actor,t);
                return;
            }
            Brace(ref actor,game.Players[seat].Hero,verb,t);
            actor.Step=0;
            strokes[seat]=-1;
        }

        // Stop the drawn lunge before another face. Only shorten the animation.
        // The weapon trail still reaches the rolled target at exactly the same tick.
        Vector2 ClearLunge(int seat,Vector2 move,int partner=-1)
        {
            float length=move.magnitude;
            if(length<1) return move;
            var actor=Body(seat);
            Vector2 direction=move/length;
            float limit=length;
            for(int i=Street?-Trip.Units:-1;i<game.Count;i++) {
                if(i==seat || (Street && i<0 && (visibleUnits&(1<<(-1-i)))==0)) continue;
                var other=cast[i<0?BossSlot-1-i:i];
                Vector2 offset=other.Chest-actor.Chest;
                float along=Vector2.Dot(offset,direction);
                if(along<=0) continue;
                float gap=(actor.Size+other.Size)*(i<0?.34f:i==partner?.52f:.37f);
                float across=Mathf.Abs(Vector2.Dot(offset,Behind(direction)));
                if(across>=gap) continue;
                float contact=Mathf.Max(0,along-Mathf.Sqrt(gap*gap-across*across));
                // Ease past a glancing obstruction instead of snapping sideways.
                float glance=Smooth((across/gap-.72f)/.28f);
                limit=Mathf.Min(limit,Mathf.Lerp(contact,length,glance));
            }
            return direction*limit;
        }

        // Both hands share a contact time. The supporter's step is shorter.
        void Swing(int seat,HitBeat beat,Vector2 point,bool support,float regret=0)
        {
            if(seat==beat.Hit.To && beat.Landed) return;
            ref var f=ref Body(seat);
            int hero=game.Players[seat].Hero;
            int verb=support?beat.Hit.PartnerVerb:beat.Hit.Verb;
            Vector2 path=point-f.Chest;
            var direction=path.normalized;
            // Keep the raised prop on the same side of the body at launch.
            // Turn toward a cross-up with the striking pose, on the way out.
            float planted=f.Left?-1:1;
            SetSwingDrawing(ref f,hero,beat);
            if(f.Pose!=4 && Mathf.Abs(direction.x)>.23f && seat!=beat.Hit.To) f.Left=direction.x<0;
            f.Step=0;
            strokes[seat]=(beat.Motion+1.5f)/5.6f;
            f.Tilt=0;
            float reach=hero==0?245:hero==3?204:hero==2?94:51;
            if(verb==7) reach+=82;
            if(verb==6) reach=0;
            if(support) reach*=.59f;
            if(!beat.Damaging) reach=24;
            float spacing=f.Size*.39f+(beat.Hit.Partner>=0?Body(beat.Hit.To).Size*.31f:0);
            float distance=Mathf.Min(reach,Mathf.Max(0,path.magnitude-spacing));
            if(verb==6) f.Ground.x-=direction.x*33*beat.Thrust;
            // Finish the same lunge rather than snapping the culprit back
            // to their start mark when their expression changes.
            if(regret!=0 && beat.Age>5 && beat.Motion>=4.1f+MissDelay(beat.Hit,seat))
                RecoverFromMiss(beat.Hit,seat,regret);
            else StrikePose(ref f,hero,verb,beat,support,regret);
            if(seat!=beat.Hit.To) {
                Vector2 move=new Vector2(direction.x*distance,Mathf.Clamp(direction.y*distance*.49f,-82,64));
                f.Stride=ClearLunge(seat,move,support?beat.Hit.From:beat.Hit.Partner);
                f.Ground+=f.Stride*beat.Thrust;
            }
            // Even a self-hit begins on the rear foot.
            f.Ground.x-=planted*BraceStep(hero,verb)*(1-beat.FlightProgress);
            if(feedback==2 && !ShowingHistory && (f.Pose==2 || f.Pose==5))
                PassBehindStrike(beat,f);
        }

        // A crossing runner can clear the actor's chest and still run into
        // the extended hammer or heel. Allow space for the entire arc.
        void PassBehindStrike(HitBeat beat,Figure actor)
        {
            var h=beat.Hit;
            float open=beat.FlightProgress*(1-Smooth((beat.Motion-.45f)/3.45f));
            if(open<=0) return;
            for(int i=0;i<game.Count;i++) {
                if(i==h.From || i==h.To || i==h.Partner) continue;
                ref var runner=ref cast[i];
                if(runner.Pose!=1) continue;
                float gap=(runner.Size+actor.Size)*.59f;
                var delta=runner.Chest-actor.Chest;
                float clear=gap-Mathf.Abs(delta.x);
                if(clear<=0 || Mathf.Abs(delta.y)>=gap) continue;
                float across=Smooth(1.53f*(1-Mathf.Abs(delta.y)/gap));
                float shift=Mathf.Min(clear,runner.Size*.44f)*open*across;
                // Pass on the same side of the extended weapon. Do not
                // push a walker back if the route goes through the centre.
                runner.Ground.x+=Mathf.Clamp(delta.x/(gap*.42f),-1,1)*shift;
            }
        }

        // A passer-by dips out of the arc and plants one foot to the side.
        // Only sprites move. The shared clock, hit and roll remain unchanged.
        Vector2 StrikePoint(HitBeat beat,Vector2 push)
        {
            var h=beat.Hit;
            var point=AimAt(beat,push);
            if(!TurnFight || !beat.Damaging || h.Cause==Technique.Overtime) return point;
            int spill=Street?Trip.Pack.Trail[beat.Index].Spill:0;
            var target=Body(h.To);
            var chest=target.Chest;
            float reach=target.Size;
            float core=(h.To<0?48:35)*beat.Power+2;
            float step=feedback==0?0:Smooth((beat.Age+2)/2)*(1-Smooth((beat.Motion-4)/4));
            for(int k=0;k<game.Count+(Street?Trip.Units:1);k++) {
                bool friend=k<game.Count;
                int unit=k-game.Count;
                if(friend) {
                    if(k==h.From || k==h.Partner || k==h.To) continue;
                } else {
                    if((h.To<0 || h.From<0) && unit==contactUnit) continue;
                    if(Street && ((visibleUnits&(1<<unit))==0 || streetHP[unit]<=0 ||
                        unitOpacity[unit]<.5f || (spill&(1<<unit))!=0)) continue;
                }
                ref var other=ref cast[friend?k:BossSlot+unit];
                float room=core+other.Size*(friend?.22f:.26f);
                if(Mathf.Abs(other.Ground.x-point.x)>=room) continue;
                Vector2 edge=NearestTorso(other,point,friend);
                float depth=room-Vector2.Distance(edge,point);
                if(depth<=0) continue;
                if(friend && step>0) {
                    // Use the two torsos for the direction. Crossing a weapon
                    // tip must never flip the dodge to the other side.
                    var away=(other.Chest-chest).normalized;
                    float amount=step*Mathf.Min(depth*1.12f,other.Size*.4f);
                    other.Ground+=away*amount;
                    other.Ground.y=Mathf.Clamp(other.Ground.y,Ring.Back-12,764);
                    other.Size-=Mathf.Max(0,away.y)*amount*.24f;
                    other.Tilt+=away.x*amount*.18f;
                    edge=NearestTorso(other,point,true);
                    room=core+other.Size*.22f;
                }
                // Keep the flash on the struck body even with motion off.
                var delta=point-edge;
                if(delta.sqrMagnitude>=room*room) continue;
                Vector2 shift=edge+delta.normalized*room-chest;
                if(Mathf.Abs(shift.x)>.36f*reach || Mathf.Abs(shift.y)>.26f*reach ||
                    Vector2.Dot(delta,chest-edge)<=0) {
                    // When the near shoulder is covered, aim across the
                    // chest rather than sliding along the outside edge.
                    edge=NearestTorso(other,chest,friend);
                    var across=chest-edge;
                    shift=across.normalized*Mathf.Max(0,room-across.magnitude);
                }
                point.x=chest.x+Mathf.Clamp(shift.x,-reach*.36f,reach*.36f);
                point.y=chest.y+Mathf.Clamp(shift.y,-reach*.32f,reach*.26f);
            }
            return point;
        }

        static Vector2 NearestTorso(Figure f,Vector2 point,bool crew)
        {
            float foot=f.Ground.y-f.Lift;
            return new Vector2(f.Ground.x,Mathf.Clamp(point.y,foot-f.Size*(crew?.69f:.61f),foot-f.Size*.39f));
        }

        Vector2 AimAt(HitBeat beat,Vector2 push)
        {
            var h=beat.Hit;
            var b=Body(h.To);
            bool same=h.From==h.To;
            var point=b.Chest;
            if(!same) point-=push*b.Size*(h.To<0?.265f:.34f);
            if(OnNight && IsFareOrScratch(h) && beat.Damaging) {
                // The receipt drops beside the cheek onto the leading shoulder.
                // Keep the missile and both ink layers on a single point.
                if(h.To>=0) return b.Chest+new Vector2(b.Left?-.26f:.26f,.055f)*b.Size;
                return b.Chest+Vector2.down*(.32f*b.Size);
            }
            if(h.To<0 && beat.Damaging) point.y+=b.Size*.065f;
            if(h.To>=0 && beat.Damaging) {
                float height=Mathf.Lerp(.24f,.35f,Mathf.Abs(push.x));
                point.y=b.Ground.y-b.Size*(same?.32f:height)-b.Lift;
            }
            if(h.To<0 && !beat.Damaging) point=b.Ground-b.Size*new Vector2(.087f,game.Stage==2?.68f:.75f);
            if(h.Partner>=0 && h.To<0 && beat.Damaging)
                point=b.Ground-new Vector2(16*push.x,b.Size*.24f);
            return point;
        }

        Vector2 ShoveVector(HitBeat beat,Vector2 push)
        {
            bool rival=beat.Hit.To<0,large=rival && !Street;
            float impulse=feedback==2 && beat.Heavy?(large?1.36f:1.17f):1;
            return new Vector2(push.x*(large?47:rival?56:76),push.y*(large?17:24))*impulse;
        }

        void Flinch(ref Figure b,HitBeat beat,Vector2 push)
        {
            int to=beat.Hit.To;
            bool rival=to<0,large=rival && !Street;
            float amount=feedback==2?1:feedback==1?.57f:.15f;
            float energy=beat.Power*amount;
            float side=Mathf.Abs(push.x)<.13f?(b.Left?1:-1):Mathf.Sign(push.x);
            float kick=beat.Knock,hold=beat.ContactPush,land=beat.Settle;
            float slide=energy*(kick+.085f*hold);
            b.Ground+=ShoveVector(beat,push)*slide;
            // The feet touch down before the body recovers. The hit pose
            // holds for the contact and a small counter-tilt brakes the skid.
            float lift=large?game.Stage==2?15:24:rival?32:48;
            float lean=hold*6+(large?8:rival?13:18)*kick-(large?5:10)*land;
            if(!rival) CrewRecoil(game.Players[to].Hero,beat,StyleAmount,ref lift,ref lean);
            else if(feedback>0) {
                int style=LandingStyle(beat);
                if(style>=0) {
                    var response=RivalResponse.Profiles[style];
                    lift*=Mathf.Lerp(1,response.Lift,StyleAmount);
                    lean+=response.Twist(beat.Motion)*StyleAmount;
                }
            }
            if(beat.Heavy && feedback==2) {
                // The shoulder gives first, the hips turn in flight and the
                // feet catch underneath. Leave the held contact pose alone.
                float flight=beat.Motion/beat.Footfall;
                lean+=(large?9:12)*Hop(flight)*(1-1.5f*flight)-5*land;
                lift*=large?1.53f:1.22f;
            }
            b.Lift=(rival?b.Lift:0)+energy*lift*beat.RecoilLift;
            b.Tilt=(Street && rival?b.Tilt:0)-side*energy*lean;
            if(!rival && beat.Motion>=beat.Footfall) {
                // Once the shoes touch down, never flash the airborne
                // drawing again, even when the skid ends before the hit.
                b.Pose=feedback>0 && beat.Motion<beat.Footfall+2.8f?PoseFrame.Brace:0;
                float centre=b.Ground.x;
                PlantFoot(ref b,game.Players[to].Hero);
                b.HeelShift=b.Ground.x-centre;
            }
            if(beat.ContactAge<beat.Freeze && feedback>0)
                b.Tint=feedback==2?(beat.Heavy?0xff9571:0xffbc96):0xffdbc9;
        }

        // A runner can clear the point of impact, then meet the shoulder
        // of the sliding victim. Let the runner make room during the recoil.
        void ClearRecoil(HitBeat beat,Figure target)
        {
            var h=beat.Hit;
            float weight=Smooth(beat.Motion/1.2f)*(1-Smooth((beat.Motion-3.6f)/3));
            if(weight<=0) return;
            for(int i=0;i<game.Count;i++) {
                if(i==h.To) continue;
                ref var runner=ref cast[i];
                if(i==h.From || i==h.Partner) {
                    // The helper can stand on the opposite side of an
                    // unlucky ally. Step back as the ally flies towards them.
                    if(feedback==2 && beat.Heavy && h.Partner>=0 && (runner.Pose==2 || runner.Pose==5)) {
                        float space=(runner.Size+target.Size)*.46f;
                        var d=runner.Chest-target.Chest;
                        float overlap=space-d.magnitude;
                        if(overlap>0) {
                            float side=game.Players[i].X-game.Players[h.To].X;
                            if(Mathf.Abs(side)<1) side=runner.Left?1:-1;
                            runner.Ground.x+=Mathf.Sign(side)*Mathf.Min(overlap,runner.Size*.62f)*weight;
                        }
                    }
                    continue;
                }
                if(runner.Pose!=1) continue;
                var delta=runner.Chest-target.Chest;
                float room=(runner.Size+target.Size)*.46f;
                float distance=delta.magnitude;
                if(distance>=room) continue;
                float t=runner.Step==0?HomeTravel(game.Players[i],runner.StepAge)/.87f:runner.StepAge/7;
                float stride=Smooth(t*6)*Smooth((1-t)*6);
                var clearance=delta*Mathf.Min(.9f,(room-distance)/Mathf.Max(1,distance));
                // A runner crossing the recoil path should step sideways, not
                // brake and jump forward. Pick the side from the fixed endpoints.
                if(runner.Step>=1 && runner.Step<=4) {
                    var p=game.Players[i];
                    var hit=game.Players[h.To];
                    var across=new Vector2(p.StartY-p.Y,p.X-p.StartX).normalized;
                    float side=Vector2.Dot(across,new Vector2(p.X-hit.X,p.Y-hit.Y));
                    float crossing=Smooth(Mathf.Abs(side)/room)*Smooth((room-distance)*2/room);
                    var bend=across*(Mathf.Sign(side)*(room-distance)*.92f);
                    clearance=Vector2.Lerp(clearance,bend,crossing);
                }
                runner.Ground+=clearance*(stride*weight);
            }
        }

        // The next actor can be the person who was just hit. StageCast
        // already posed the upcoming wind-up. Let the planted foot carry
        // into it instead of replacing a crouch with a raised weapon.
        void RecoverStance(ref Figure body,Figure ready,HitBeat beat)
        {
            if(!beat.QuickReturn || beat.Motion<=beat.Footfall) return;
            float t=Smooth((beat.Motion-beat.Footfall)/(beat.RecoilEnd-beat.Footfall));
            if(beat.Hit.To>=0) body.Lift+=ready.Lift*t;
            if(beat.Hit.To>=0 || !Street) body.Tilt+=ready.Tilt*t;
            if(t<.65f) return;
            body.Pose=ready.Pose;
            body.Step=ready.Step;
            body.Left=ready.Left;
        }

        // Use the same posed cast for the contact point, the depth sort
        // and the checks along each arc, including the slow replay.
        void PoseExchange(HitBeat beat,float tick,float wind,
            out Vector2 push,out Vector2 point,out Vector2 origin)
        {
#if FESTIVAL_PROBE
            candyRecipient=-1;
#endif
            var h=beat.Hit;
            visibleTurn=page==Page.Game?TurnReadout.Live(game,beat):default;
            StageCast(beat,tick,wind);
            push=Vector2.right;
            point=origin=Vector2.zero;
            if(h!=null && beat.Age<16) {
                ref var a=ref Body(h.From);
                ref var b=ref Body(h.To);
                origin=b.Ground;
                bool same=h.From==h.To;
                push=same?new Vector2(b.Left?1:-1,0):(b.Chest-a.Chest).normalized;
                if(same && h.Partner>=0) push=(b.Chest-Body(h.Partner).Chest).normalized;
                if(OnNight && IsFareOrScratch(h)) push=Vector2.up;
                point=StrikePoint(beat,push);
                if(h.Cause==Technique.Overtime && feedback>0 && beat.Motion<8) PlaceRuling(beat,point);
                float regret=RegretLean(beat,wind,h.From);
                float assist=RegretLean(beat,wind,h.Partner);
                if(beat.Age>=-2 && beat.Motion<6.1f && h.Cause!=Technique.Overtime) {
                    if(h.From>=0) {
                        Swing(h.From,beat,point,false,regret);
                        if(h.Partner>=0) Swing(h.Partner,beat,point,true,assist);
                    } else if(!(same && beat.Landed) && !(OnNight && IsFareOrScratch(h))) {
                        a.Pose=1;
                        if(same) RivalMisfire(ref a,beat);
                        else {
                            a.Left=push.x<0;
                            a.Ground+=new Vector2(push.x*98,push.y*58)*beat.Thrust;
                            a.Lift=Hop(beat.FlightProgress)*(game.Stage==1?45:22);
                        }
                    }
                } else {
                    if(regret!=0) RecoverFromMiss(h,h.From,regret);
                    else CatchStrike(h.From,beat);
                    if(assist!=0) RecoverFromMiss(h,h.Partner,assist);
                    else CatchStrike(h.Partner,beat);
                }
                if(h.To>=0 && beat.Landed && beat.Damaging && beat.Motion==0 && feedback==2 && !ShowingHistory)
                    b.Compressed=true;
                if(beat.Thrown) ThrowBody(beat,push);
                else if(beat.Landed && !beat.Lifted && beat.Motion<8.2f) {
                    if(beat.Damaging) {
                        var ready=b;
                        b.Pose=3;
                        b.Step=0;
                        if(h.To>=0) strokes[h.To]=-1;
                        if(!same && Mathf.Abs(push.x)>.22f) b.Left=push.x>0;
                        Flinch(ref b,beat,push);
                        if(b.Compressed) PlantFoot(ref b,game.Players[h.To].Hero);
                        if(h.To>=0 && feedback>0) ClearRecoil(beat,b);
                        RecoverStance(ref b,ready,beat);
                    } else if(OnNight && h.Delta==0 && h.Blocked>0) {
                        HoldShield(ref b,beat,push);
                    } else if(h.To>=0 && h.Delta>0) {
                        ReceiveCandy(ref b,beat);
                    } else if(h.To<0 && h.Delta>0) {
#if FESTIVAL_PROBE
                        beforeRivalHeal=b;
#endif
                        ReceiveRivalHeal(ref b,beat);
                    }
                }
            }

            ReactToFinish(beat);
            if(Street) TumbleToys(beat,tick);
        }

        bool Splitting(HitBeat beat) => feedback==2 && !ShowingHistory && beat.Burst && beat.Motion<7.2f &&
            beat.Hit.Double && !beat.Finisher && !game.Picking &&
            EventOverDouble(beat.Hit.From,game.Turn?.Stub??0,game.Turn?.Gilded??0)==0 &&
            beat.Hit.Combo==0 && beat.Hit.Tape==0 && !(OnNight && Trip.Mounted(beat.Hit));

        // Pool the graphics and compile the first contact paths before the
        // first visible frame. The preview owns no match, RNG, input or sound.
        void PrimeStrike()
        {
#if FESTIVAL_PROBE
            double start=Time.realtimeSinceStartupAsDouble;
#endif
            var frame=new Frame {
                Phase=Phase.Fight,Team=40,MaxTeam=40,Enemy=24,MaxEnemy=28,
                Players=new[] {
                    new Fighter { Hero=0, X=340, StartX=340, Y=680, StartY=680 },
                    new Fighter { Hero=1, X=1260, StartX=1260, Y=360, StartY=360 }
                }
            };
            frame.Hits.Add(new Impact { From=0, To=-1, Cause=Technique.Basic, Verb=5, Delta=-4 });
            screenView=frame;
            try {
                ui.Begin();
                const float tick=HitBeat.Flight+1;
                DrawExchange(new HitBeat(frame,tick),tick,0,playSound:false);
                ui.End();
                Canvas.ForceUpdateCanvases();
            } finally {
                screenView=null;
                stageLights=null;
                numberAt=-1;
                contactPrint=slashPrint=numberRect=default;
                ui.Begin();
                ui.End();
            }
#if FESTIVAL_PROBE
            strikeLoadMs=(Time.realtimeSinceStartupAsDouble-start)*1000;
#endif
        }

        void DrawExchange(HitBeat beat,float tick,float wind,bool playSound=true)
        {
#if FESTIVAL_PROBE
            headlineShown=punchedNumber=null;
            tornAt=-1;
            plungerOwner=plungerAction=null;
            printedSeal=headlineSeal=-1;
            shownRuling=int.MinValue;
#endif
            contactPrint=slashPrint=default;
            var h=beat.Hit;
            PoseExchange(beat,tick,wind,out var push,out var point,out var origin);
            var stunt=Street?RideEmployee(wind):default;
            if(playSound) ExchangeSound(beat,wind);
            if(CameraMoves && !ShowingHistory && beat.Shock>0) {
                float strength=(feedback==2?1:.36f)*beat.Power;
                ui.ArenaOffset=strength*(push*(beat.Heavy?11:7)*beat.Kick+
                    Behind(push)*(beat.Heavy?4:2)*beat.Shock*Hop(beat.ContactAge/2));
            }
            if(beat.Slam>0 && CameraMoves && !ShowingHistory)
                ui.ArenaOffset+=Vector2.up*(Mathf.Cos(beat.FloorAge*3.4f)*beat.Slam*feedback*3);
            var baseOffset=ui.ArenaOffset;
            bool open=game.Turn!=null && screenView==null && !ShowingHistory;
            var park=open?new RideMotion(game,beat,origin,RideTime(),tick,feedback,Tray(),rideTargets,MarkReceivers(),stunt,RoadFrame(tick,wind),ReadFloor(beat,tick)):default;
            if(open && CameraMoves) ui.ArenaOffset+=new Vector2(park.Pan*.56f,0);
#if FESTIVAL_PROBE
            probeRide=park;
            impactPush=push;
            backdropShift=ui.ArenaOffset;
            actorShift=baseOffset;
#endif
            if(Street) DrawRoad();
            else ui.Art(Venue,-1,-24,-13.5f,1648,927);
            if(feedback==2 && !ShowingHistory) ui.RememberStage();
            if(!ShowingHistory && !OnNight) ui.Lights(new PierCue(game.Stage,feedback,tick,beat));
            ui.ArenaOffset=baseOffset;
            if(open) ui.Midway(park);
            KeepInside();
            TheatreShade(tick);
            if(Street && Trip.Detour!=0) DetourFloor();
            if(Street && Trip.Parade!=0) ParadeFloor(beat);
            if(Street && Trip.Booth!=0) BoothFloor(beat);
            DrawTurnSteps(beat);
            leftSignal=rightSignal=default;
            for(int i=0;i<game.Count;i++) crewSignals[i]=default;
            DrawSkid(beat,push);
            DrawFloor(beat,wind);
#if FESTIVAL_PROBE
            drawnTicket=0;
#endif
            if(open && TicketPanel) TicketCurtain(game.Turn,tick);
            ScatterSplash(beat);
            ScatterToys(beat,tick);
            LandingDust(beat);
            if(beat.Recap) ui.Box(-16,-16,1632,932,Ink,0,.14f);
            if(beat.Finisher && beat.Shock>0) ui.Box(-16,-16,1632,932,Ink,0,.18f*beat.Shock*feedback*.5f);
#if FESTIVAL_PROBE
            finalBorder=splitTicket=false;
#endif
            bool replaced=Street && h!=null && h.To<0 && Trip.Refill &&
                Trip.Pack.LastEntry==h.At && Trip.Pack.Down[contactUnit]==h.At;
            bool strike=!game.Picking && h!=null && beat.Age<(replaced?StreetHandoff:15);
            stageLights=strike?StageLights(beat,point,push,origin):null;
            InkShape ticket=null;
            if(feedback==2 && !ShowingHistory && beat.Thrown && !beat.Recap && beat.Motion<5.4f) {
                ui.LastStrike(point,Smooth(beat.Motion/5.4f),h.To>=0?0:h.From<0?2:Weapon(h.From));
#if FESTIVAL_PROBE
                finalBorder=true;
#endif
            } else if(Splitting(beat)) {
                ticket=ui.ReserveTicket(point,beat.Motion/7.2f);
#if FESTIVAL_PROBE
                splitTicket=true;
#endif
            } else if(feedback==2 && !ShowingHistory && beat.Burst) {
                float progress=Smooth(beat.Motion/(beat.Finisher?8:5));
                ui.Rays(point,progress,(beat.Finisher?.98f:.77f)*(1-progress));
            }
            ui.NextGroup();
            // The opened capsule and loose tokens fly behind faces and held props.
            if(h!=null && h.Cause==Technique.Pouch && beat.Landed) OpenCapsule(beat,point);
            if(open) { BroadcastBurst(beat,point); StampBurst(beat,point); }
#if FESTIVAL_PROBE
            counterWidth=0; counterCrossing=healCrossing=float.NaN;
            loopHero=-1;
            bumperAt=-1;
            heartHop=-1;
            candyInAir=-1;
#endif
            if(strike) {
                if(beat.Landed) PrintContact(beat,point,push,false);
                ui.StartTrail();
                StrikeFlight(beat,point,push);
                ui.EndTrail();
                if(OnNight && h.Blocked>0) DrawBumper(beat,push);
            }
            // Popcorn and rings frame a struck or healed teammate. The
            // small impact print and the signed result remain in front.
            if(strike && beat.Landed && h.Partner>=0 && h.To>=0) DuoBurst(beat,point);
            if(open) { TossShoe(tick); PassMachine(tick); }
            LooseProp(beat);
            ReadyProps(beat,wind);
            ui.LightingCast=true;
            PaintCast(h,beat);
            ui.LightingCast=false;
            if(open) ui.Midway(park,true);
            ui.NextGroup();
            numberRect=default;
            if(strike && beat.Landed) {
                if(stageLights!=null && h.Delta!=0) ui.ReserveSparks().CatchLight(stageLights);
                PendantBurst(beat,point);
                StrikeContact(beat,point,push);
                if(beat.Age<13 && NightTune.Is(h.Source-1)) ReturnParcel(beat,point);
            }
            if(stageLights!=null) stageLights.LeaveSpace(numberRect);
            if(ticket!=null) {
                var edge=numberRect.width>0?new Vector2(Mathf.Sign(numberRect.center.x-point.x),
                    splitBelow?numberRect.yMax:-numberRect.yMin):default;
                ticket.DoubleTicket(point,edge,Weapon(h.From),beat.Motion/7.2f);
            }
            if(strike && beat.Landed && beat.Age<11 && NightKick.Is(h.Source-1)) ShoeBurst(beat,point);
            else if(strike && beat.Landed && beat.Age<11 && NightDodge.Is(h.Source-1)) CourtBurst(beat,point);
            else { skyBounds=default; skyBeat=-1; }
            if(open) { LaunchGear(beat,tick); FoldBag(tick); LaunchRing(tick); FillCup(tick); LiftPendant(tick); PassBall(tick); PassCase(tick); RaiseBroadcast(wind); RaiseStamp(wind); }
            if(Street) {
                StreetEffects(beat);
                StreetLife(beat);
            }
        }

        int OrderCast(Impact h,HitBeat beat)
        {
            // Order by the actual feet as players cross lanes. Draw a striking player last.
            bool striking=h!=null && beat.Thrust>.06f;
            bool contact=TurnFight && beat.Damaging && beat.Landed && beat.Motion<4;
            int count=0;
            for(int seat=Street?-Trip.Units:-1;seat<game.Count;seat++) {
                if(Street && seat<0 && (visibleUnits&(1<<(-1-seat)))==0) continue;
                int at=count++;
                bool lead=striking && seat>=0 && (seat==h.From || seat==h.Partner);
                bool recipient=contact && seat==(h.To<0?-1-contactUnit:h.To);
                float depth=lead?2000:recipient?1500:cast[seat<0?BossSlot-1-seat:seat].Ground.y;
                // A defeated unit spinning out of a crowded lane should
                // never pass over the face of a teammate still in play.
                if(Street && seat<0 && !recipient && streetHP[-1-seat]<=0 && beat.Prize!=-1-seat) depth-=1000;
                while(at>0 && depth<orderDepth[at-1]) {
                    orderDepth[at]=orderDepth[at-1];
                    orderSeat[at]=orderSeat[at-1];
                    at--;
                }
                orderDepth[at]=depth;
                orderSeat[at]=seat;
            }
            return count;
        }

        // A lunge can pass upstage of another employee. When the two bodies
        // meet at different heights, draw the lower face over the higher shoe.
        // Compare the painted feet, including the lift of a jump or knockback.
        void LayerCrew(int count)
        {
            if(!TurnFight || game.Picking) return;
            for(int i=count-1;i>0;i--) {
                int near=orderSeat[i];
                if(near<0) continue;
                for(int j=i-1;j>=0;j--) {
                    int far=orderSeat[j];
                    if(far<0) continue;
                    var a=cast[near]; var b=cast[far];
                    // At the same depth the hit reaction identifies which friend was struck.
                    // Two strikers share the same priority. In a duet, put
                    // the lower face in front of the higher partner's shoe.
                    float gap=b.Pose==3 && a.Pose!=3?-.14f:b.Pose==2 && a.Pose==2?0:.28f;
                    if(Mathf.Abs(a.Ground.x-b.Ground.x)>.33f*(a.Size+b.Size) ||
                        b.Ground.y-b.Lift-(a.Ground.y-a.Lift)<gap*b.Size) continue;
                    for(int k=j;k<i;k++) orderSeat[k]=orderSeat[k+1];
                    orderSeat[i]=near=far;
                }
            }
        }

        // Reuse the attacker's actual atlas frame and lunge. The wake is
        // projected back along the motion vector, not towards a future target.
        void PaintRush(HitBeat beat,int seat)
        {
            if(seat<0 || seat==beat.Hit.To) return;
            if(game.Turn?.Kind==Surprise.Mask && game.Turn.Star==seat) return;
            var f=cast[seat];
            if(f.Pose!=2 || f.Stride.sqrMagnitude<36*36) return;
            var motion=f.Stride*beat.Thrust;
            motion.y-=f.Lift*.83f;
            float reach=motion.magnitude;
            float alpha=Smooth((reach-36)/65)*(1-Smooth((beat.Motion-.09f)/2.17f));
            if(alpha<.018f) return;
            var path=motion*(Mathf.Min(reach*.91f,172)/reach);
            int hero=game.Players[seat].Hero;
            ui.AfterImage(hero,f.Drawing,f.Left,f.Ground-Vector2.up*f.Lift,
                f.PrintSize(hero),f.Tilt,path,alpha);
        }

        void PaintCast(Impact h,HitBeat beat)
        {
            if(stageLights!=null && beat.Landed && beat.Damaging && beat.Motion<2.3f) {
                PaintRush(beat,h.From);
                if(h.Partner>=0) PaintRush(beat,h.Partner);
            }
            // Paint both performers' follow-through before any body. A
            // raised popcorn cup can be on the far side of the owner's face.
            if(feedback>0) for(int i=0;i<game.Count;i++) {
                float t=strokes[i];
                if(t<0 || t>=1) continue;
                var f=cast[i];
                int hero=game.Players[i].Hero;
                if(feedback==2 && !ShowingHistory && h!=null && (i==h.From || i==h.Partner) &&
                    !(game.Turn?.Kind==Surprise.Mask && game.Turn.Star==i)) {
                    if(f.Pose==2 || f.Pose==5)
                        ui.ReserveSparks().Carry(f.Chest,WeaponPoint(f,hero),hero,f.Size,f.Left,
                            beat.Motion,beat.ContactAge,f.Pose==5);
                } else if(f.Pose!=1) WeaponTrail(f,hero,t);
            }
            int count=OrderCast(h,beat);
            LayerCrew(count);
            for(int i=0;i<count;i++) {
                int seat=orderSeat[i];
                if(seat>=0) DrawFighter(seat);
                else if(Street) DrawStreetUnit(-1-seat,beat);
                else DrawOpponent(beat);
            }
        }

        readonly float[] orderDepth=new float[BossSlot+6];
        readonly int[] orderSeat=new int[BossSlot+6];
        void KeepInside()
        {
            for(int i=0;i<game.Count;i++) {
                ref var f=ref cast[i];
                // A sideways knockback rotates the whole trimmed sprite around
                // its centre. Include the overlay stroke and the moving camera.
                int hero=game.Players[i].Hero;
                int cel=f.Drawing;
                var frame=PoseFrame.At(PoseFrame.CrewSheet(hero,cel),PoseFrame.CrewCell(hero,cel));
                float halfUnit=.5f*f.PrintSize(hero)/PoseFrame.Cell;
                float pad=Street?5:0,angle=f.Tilt*Mathf.Deg2Rad;
                float w=(frame.Right-frame.Left)*halfUnit+pad,h=(frame.Bottom-frame.Top)*halfUnit+pad;
                float c=Mathf.Abs(Mathf.Cos(angle)),s=Mathf.Abs(Mathf.Sin(angle));
                float edge=Mathf.Max(w*c+h*s,TurnFight?MarkWidth(f.Size,false)*.5f:f.Size*.49f);
                float top=(2*frame.Ground-frame.Top-frame.Bottom)*halfUnit+h*c+w*s;
                f.Ground.x=Mathf.Clamp(f.Ground.x,edge+9-ui.ArenaOffset.x,1591-edge-ui.ArenaOffset.x);
                f.Ground.y=Mathf.Clamp(f.Ground.y,Ring.Back-12,764);
                // The action strip sits below the health bar during a hit.
                // Preserve the jump at the sides, including camera movement.
                float centre=f.Ground.x+ui.ArenaOffset.x;
                bool underTitle=(TurnFight && !game.Picking || Replay) && centre+edge>350 && centre-edge<1190;
                float ceiling=(underTitle?163:134)-ui.ArenaOffset.y+top;
                f.Ground.y=Mathf.Max(f.Ground.y,ceiling);
                f.Lift=Mathf.Min(f.Lift,f.Ground.y-ceiling);
                spots[i]=f.Ground;
                sizes[i]=f.Size;
                lifts[i]=f.Lift;
            }
        }
        void DrawOpponent(HitBeat beat)
        {
            var f=cast[BossSlot];
            float x=f.Ground.x,y=f.Ground.y;
            if(game.Night!=null) {
                ui.Oval(x,y,f.Size*.83f,f.Size*.117f,Ink,0,.22f);
                float scale=f.Pose==3?.96f:f.Pose==1?1.06f:1;
                ui.Rival(game.Night.Enemy,x,y-f.Lift,f.Size*1.16f,f.Size*scale,!f.Left,1,f.Tilt,f.Tint,baseLean:f.ResponseLean);
                return;
            }
            ui.Oval(x,y,f.Size*.84f-f.Lift,f.Size*.13f,Ink,0,.21f);
            RivalDrawing(beat,ref f,out string atlas,out int index);
            ui.Actor(atlas,index,f.Ground.x,f.Ground.y,f.Size,!f.Left,f.Lift,f.Tilt,f.Tint);
        }

        // The hit print and the actor must use the same drawing and sole
        // pivot. Changing the battle body itself would move scores and trails.
        void RivalDrawing(HitBeat beat,ref Figure f,out string atlas,out int index)
        {
            int stage=game.Stage;
            atlas=stage==2?"Plush":f.Pose==3?"RivalHit":"Rivals";
            index=stage==2?(f.Pose==3?2:f.Pose==4?3:f.Pose):stage*2+(f.Pose==1 || f.Pose==3 && beat.Heavy?1:0);
            if(feedback==2 && !ShowingHistory && f.Pose==3 && beat.Landed && beat.Heavy) {
                // Compress on the held frame, spring up in the hit drawing,
                // then brace on landing. The soft toy flops onto its back.
                bool landed=beat.Thrown?beat.FloorAge>=0:beat.Motion>=beat.Footfall;
                if(beat.Motion==0 || (landed && stage==2)) {
                    atlas="RivalSquash";
                    index=landed?3:stage;
                } else if(landed) index=stage*2;
            }
            if(f.ResponseLean!=0) {
                // The quick rivals have different amounts of transparent
                // padding below their feet. Pivot at the drawn sole.
                var art=PoseFrame.At(atlas,index);
                float height=(2*art.Ground-art.Top-art.Bottom)*f.Size/PoseFrame.Cell;
                var pivot=Board.BaseOffset(height,f.Tilt,f.ResponseLean);
                f.Ground+=pivot;
                f.Tilt+=f.ResponseLean;
            }
        }

        void DrawFighter(int i)
        {
            var f=cast[i];
            int hero=game.Players[i].Hero;
            float x=f.Ground.x,y=f.Ground.y,size=f.Size;
            ui.Oval(x,y+3,size*.82f-f.Lift*.6f,size*.15f,0x442859,0,.30f);
            if(!TurnFight || !visibleTurn.Active(i) && !visibleTurn.Hit(i)) {
                ui.Oval(x,y+2,size*.86f,size*.16f,Ink,5);
                ui.Oval(x,y+2,size*.85f,size*.15f,Colors[hero],3);
                if(i==me) ui.Oval(x,y+2,size*.95f,size*.21f,White,3);
            }
            var turn=game.Turn;
            bool costume=turn?.Kind==Surprise.Mask && turn.Star==i && turn.Step!=TurnStep.Showing;
            if(costume) {
                float scale=MaskTicket.Fit(turn.Stub)==MaskTicket.Giant?1.12f:1;
                float bob=feedback==0?0:Mathf.Sin((Present-turn.At)*.43f);
                float side=Mathf.Min(size*scale,(Mathf.Min(x,1600-x)-12)*1.58f);
                WearCostume(ui,hero,turn.Stub,x,y-f.Lift-Mathf.Max(0,bob)*3,side,f.Left,
                    Mathf.Clamp(f.Tilt,-11,11)+bob*2,f.Tint,i==me);
            } else ui.Crew(hero,f.Drawing,x,y,f.PrintSize(hero),f.Left,f.Lift,f.Tilt,f.Tint,rim:Street?i==me?3.4f:2.4f:0,mine:i==me);
#if FESTIVAL_PROBE
            if(kind=="night" || kind=="turns") {
                float margin=ui.ActorClearance(Street || costume);
                if(margin<8.9f) CheckThat(false,"cropped employee "+hero+"/"+f.Pose+" left="+margin);
                edgeTests++;
                closestInk=Mathf.Min(margin,closestInk);
            }
#endif
        }
    }
}
