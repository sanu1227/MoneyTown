using UnityEngine;
using static Sillyeok.Board;

namespace Sillyeok
{
    public sealed partial class FestivalGame
    {
        // The first four styles belong to the players, the next three to their opponents.
        static readonly int[] Stain={0xde1821,0x125cbd,0xef700b,0x712bca,0xd85715,0xb92636,0xc11f15};
        static readonly int[] Spark={0xffdc35,0x84fcff,0xffed71,0xf1ceff,0xffd13a,0xffdd71,0xffb83b};
        static readonly string[] Letter={ "쿵!", "쨍!", "팝!", "퍽!", "짤랑!", "쿵!", "푹!" };
        int Weapon(int seat) => seat<0 ? 4+game.Stage : game.Players[seat].Hero;

        void Slash(Vector2 a,Vector2 c,Vector2 b,float width,int style,float alpha,MaterialHit surface=MaterialHit.None)
        {
            width*=.70f;
            ui.Stroke(a,c,b,width+4,Ink,alpha);
            int stain=surface==MaterialHit.None?Stain[style]:RivalImpact.Paint[(int)surface];
            int spark=surface==MaterialHit.None?Spark[style]:RivalImpact.Light[(int)surface];
            ui.Stroke(a,c,b,width,stain,alpha);
            ui.Stroke(a,c,b,width*.63f,spark,alpha);
            ui.Stroke(a,c,b,width*.23f,White,alpha);
        }

        void WeaponTrail(Figure f,int hero,float t)
        {
            // Carry the curve from the weapon tip into the follow-through.
            float sign=f.Left?-1:1;
            Vector2 At(float u,float v) => f.Chest+new Vector2(sign*u,v)*f.Size;
            float alpha=(1-Smooth((t-.48f)*2))*(feedback==1?.56f:1);
            Vector2 tip=WeaponPoint(f,hero);
            if(hero==1) {
                var bell=tip;
                float r=(.13f+.42f*t)*f.Size;
                ui.Oval(bell.x,bell.y,r,r,Ink,7,alpha);
                ui.Oval(bell.x,bell.y,r,r,Aqua,4,alpha);
                ui.Oval(bell.x,bell.y,r*.72f,r*.72f,White,3,alpha);
            } else if(hero==0) {
                if(f.Pose==4) return;
                var from=f.Pose==2?At(-.14f+.55f*t,-.44f):At(.18f,-.41f);
                Slash(from,At(.62f,-.68f+.43f*t),tip,20,hero,alpha);
            } else if(hero==2) {
                for(int i=0;i<3;i++) {
                    float k=i*.1f;
                    var start=tip+new Vector2(-sign*.04f,k*.58f)*f.Size;
                    Slash(start,At(.79f,-.42f+k),At(.59f,.02f+.3f*t+k),10-i,hero,alpha);
                }
            } else {
                Slash(At(-.08f,.26f),At(.37f,.22f),tip,18,hero,alpha);
                ui.Stroke(At(.05f,.31f),At(.4f,.27f),tip+Vector2.up*(f.Size*.07f),5,White,alpha);
            }
        }

        // Traces and airborne items pass behind faces. Sparks and the
        // actual signed result are painted on top at contact.
#if FESTIVAL_PROBE
        int shownRuling;
        Vector2 rulingPoint;
#endif
        Vector2 rulingRest;
        // Select a pocket before the loser is launched. Keep it through the
        // impact so that a hopping character cannot flip the ticket mid-air.
        int rulingAt;
        Vector2 rulingAnchor;
        void PlaceRuling(HitBeat beat,Vector2 point)
        {
            int at=beat.Hit.At*2+(beat.Recap?1:0);
            if(rulingAt==at && (point-rulingAnchor).sqrMagnitude<32*32) return;
            rulingAt=at;
            rulingAnchor=point;
            float side=point.x>800?-1:1;
            float best=float.MaxValue;
            for(int i=0;i<12;i++) {
                int row=i%4;
                float dx=i<4?215:i<8?128:310;
                float dy=row==0?57:row==1?-72:row==2?185:-189;
                float x=Mathf.Clamp(point.x+dx*side,153,1447);
                float y=Mathf.Clamp(point.y+dy,258,647);
                var p=new Vector2(x,y);
                float near=Mathf.Max(0,202-(p-point).magnitude);
                float cost=i*230+near*near*2+Crowd(x,y,beat.Hit.To,120);
                if(cost>=best) continue;
                best=cost;
                rulingRest=p;
            }
        }

        // The draw has no attacking employee. Point the stamp in from the
        // free side of the target and punch it on the same beat as the HP.
        void SendRuling(HitBeat beat,Vector2 point)
        {
            if(ShowingHistory || feedback==0 || beat.Motion>=8 ||
                (!beat.Landed && (feedback<2 || beat.FlightProgress<=0))) return;
            int code=VerdictOf(beat.Hit);
            bool full=feedback==2;
            float enter=full?1-beat.FlightProgress:0;
            float tear=full?Smooth(beat.Motion/5.5f):0;
            float leave=full?Smooth((beat.Motion-5)/3):0;
            float side=rulingRest.x>point.x?1:-1;
            var p=rulingRest+new Vector2(side*(36*enter+tear*11),-76*enter-11*tear);
            float zoom=(full?.87f+.21f*beat.Shock:.73f)*(1-leave)*(.6f+.4f*beat.FlightProgress);
            if(full && beat.Motion<4) {
                var tip=Vector2.Lerp(p,point,beat.FlightProgress);
                var tail=Vector2.Lerp(p,point,Smooth(beat.Motion/4));
                var bend=(tip+tail)*.5f-Vector2.up*18;
                float size=1-Smooth(beat.Motion/4);
                ui.Stroke(tail,bend,tip,24*size,Ink);
                ui.Stroke(tail,bend,tip,15*size,code==BlackTicket.Fired?Coral:Sun);
                ui.Stroke(tail,bend,tip,6*size,White);
            }
            ui.Ruling(code,p,zoom,enter>0?-enter:tear,side*(-12-23*enter+5*tear));
#if FESTIVAL_PROBE
            shownRuling=code;
            rulingPoint=p;
#endif
        }

        void StrikeFlight(HitBeat beat,Vector2 point,Vector2 push)
        {
            var h=beat.Hit;
            if(h.Cause==Technique.Overtime) { SendRuling(beat,point); return; }
            // Candy flies back from the one who paid. When the tiger pays itself
            // the previous victim is the tiger, not the eventual beneficiary.
            int origin=h.Cause==Technique.Bloom && beat.Index>0?game.Hits[beat.Index-1].To:h.From;
            var a=Body(origin);
            int style=Weapon(h.From);
            Vector2 from=origin==h.To?a.Chest:StrikeOrigin(origin,point,beat);
            if(h.Cause==Technique.Payback && !beat.Landed) {
                SendReturn(beat,a,point);
                return;
            }
            if(h.Cause==Technique.Pouch && !beat.Landed) {
                float travel=beat.FlightProgress;
                var gift=Vector2.Lerp(from,point,travel);
                if(feedback>0) gift.y-=Hop(travel)*66;
                DrawCapsule(gift,1,feedback>0?travel*320:0);
                return;
            }
            if(h.Partner>=0 && h.Partner!=h.To) {
                Vector2 assist=StrikeOrigin(h.Partner,point,beat);
                if(h.Delta>0) CandyTrail(beat,assist,point,h.Partner,true);
                else if(h.Delta==0) NeutralPath(beat,assist,point);
                else if(beat.Motion<4 && beat.FlightProgress>0)
                    SendStrike(beat,Weapon(h.Partner),assist,point,(point-assist).normalized,true);
            }
            if(h.Delta>0) CandyTrail(beat,from,point,origin);
            else if(h.Delta==0) {
                if(origin!=h.To) NeutralPath(beat,from,point);
            } else if(h.From==h.To && beat.Motion<4 && beat.FlightProgress>0) {
                // A rival's own goal is a reveal. Don't show a return
                // arrow before the damage is public, even during a replay.
                bool own=beat.RivalBackfire && beat.Landed && feedback>0 && !ShowingHistory;
                if(own || CounterKick(h) && beat.Landed || ContactGesture(h,style)!=0) LoopStrike(beat,style,point,push);
            } else if(h.From!=h.To && beat.Motion<4 && beat.FlightProgress>0 &&
                h.Cause!=Technique.Pouch && h.Cause!=Technique.Payback) {
                if(OnNight && h.From<0) RivalFlight(beat,NightMaterial(beat),from,point);
                else {
                    int code=PartSource(h);
                    if(code>=0) PartFlight(beat,code,from,point);
                    else SendStrike(beat,style,from,point,push);
                }
            }
            // When a duet hits one of its own performers there is only
            // one incoming trail. Curl the other performer's own ink back
            // at contact, after both the name and the result are public.
            if(h.Partner>=0 && (h.From==h.To || h.Partner==h.To) && h.Cause==Technique.Duet &&
                h.Order==0 && h.Delta<0 && beat.Landed && beat.Motion<4 && feedback>0 && !ShowingHistory)
                LoopStrike(beat,Weapon(h.To),point,push);
            if(OnNight) NightProjectile(beat,from,point);
        }

        // A self-hit has no line between two fighters. Curl the attack
        // out in the direction of the swing and back into its own impact.
        // Both halves share a vertical tangent at the turn. Only draw the
        // part the weapon has covered, then pull in the tail after hit stop.
        void LoopStrike(HitBeat beat,int style,Vector2 point,Vector2 push)
        {
            float sweep=Mathf.Clamp01(1+beat.Age/HitBeat.Flight);
            float fade=1-Smooth(beat.Motion/4);
            bool rival=beat.Hit.From<0;
            var surface=rival?NightMaterial(beat):MaterialHit.None;
            bool paired=beat.Hit.Partner>=0;
            float size=Body(beat.Hit.To).Size;
            float width=rival?Mathf.Clamp(size*.91f,113,223):
                paired?Mathf.Clamp(size*1.22f,160,211):Mathf.Clamp(size*1.07f,130,178);
            // The signed value sits on the outside shoulder. Return from
            // the inside so the head of the arrow clears the number.
            var away=(paired?point.x>=800:push.x>0)?Vector2.left:Vector2.right;
            if(rival && (point.x+width*away.x<26 || point.x+width*away.x>1574)) away=-away;
            var far=point+width*away;
            var bend=far+Vector2.down*(width*.22f);
            var start=point+width*(away*.21f+Vector2.down*.43f);
            var top=far+Vector2.down*(width*.57f);
            var bottom=2*bend-top;
            float first=2*(1-fade),last=2*sweep;
            Segment(start,top,bend,Mathf.Clamp01(first),Mathf.Clamp01(last));
            Segment(bend,bottom,point,Mathf.Clamp01(first-1),Mathf.Clamp01(last-1));
            if(feedback==2 && sweep>.42f && fade>.22f) {
                // A short arrowhead follows the loop, stopping just outside
                // the burst so its direction remains legible while frozen.
                float t=Mathf.Min(.48f,Mathf.Max(0,last-1));
                var c=Vector2.Lerp(bend,bottom,t);
                var d=Vector2.Lerp(bottom,point,t);
                var tip=Vector2.Lerp(c,d,t);
                var u=(d-c).normalized;
                float scale=Mathf.Min(1,7*(sweep-.42f))*width*.145f;
                if(paired) {
                    // Duets have no separate claw print. Reserve the outline
                    // of the two wings for the existing nameplate layout.
                    var mid=tip-u*scale;
                    var wing=Behind(u)*(.88f*scale);
                    var lo=Vector2.Min(tip,Vector2.Min(mid-wing,mid+wing))+ui.ArenaOffset;
                    var hi=Vector2.Max(tip,Vector2.Max(mid-wing,mid+wing))+ui.ArenaOffset;
                    slashPrint=Rect.MinMaxRect(lo.x-7,lo.y-7,hi.x+7,hi.y+7);
                }
                for(int layer=0;layer<2;layer++) {
                    int color=layer==0?Ink:White;
                    for(int i=-1;i<=1;i+=2)
                        ui.Line(tip-(u+Behind(u)*i*.88f)*scale,tip,layer==0?13:7,color,fade);
                }
            }
#if FESTIVAL_PROBE
            loopHero=style;
            loopTravel=sweep;
            loopPoint=point;
#endif
            void Segment(Vector2 a,Vector2 c,Vector2 b,float lo,float hi)
            {
                if(lo>=hi) return;
                var left=Vector2.Lerp(a,c,lo);
                var right=Vector2.Lerp(c,b,lo);
                var head=Vector2.Lerp(left,right,lo);
                var tail=Vector2.Lerp(Vector2.Lerp(a,c,hi),Vector2.Lerp(c,b,hi),hi);
                Slash(head,head+(right-left)*(hi-lo),tail,feedback==1?16:24,style,fade,surface);
            }
        }

#if FESTIVAL_PROBE
        int loopHero=-1;
        float loopTravel;
        Vector2 loopPoint;
#endif

        // Keep the final fraction of the actual path. A shortened chord with
        // the original bend would curl back into the victim during recoil.
        readonly struct FlightTrail
        {
            public readonly Vector2 Tail,Control,Tip;
            public FlightTrail(Vector2 from,Vector2 to,float bow,float travel,float fraction)
                :this(from,to,Vector2.down*bow,travel,fraction) {}
            public FlightTrail(Vector2 from,Vector2 to,Vector2 bend,float travel,float fraction)
            {
                float span=travel*fraction;
                Tail=Point(from,to,bend,travel-span);
                Tip=Point(from,to,bend,travel);
                Control=(Tail+Tip)*.5f+bend*(span*span);
            }
            static Vector2 Point(Vector2 from,Vector2 to,Vector2 bend,float t) =>
                Vector2.Lerp(from,to,t)+bend*(2*t*(1-t));
            public Vector2 At(float t) =>
                Vector2.Lerp(Vector2.Lerp(Tail,Control,t),Vector2.Lerp(Control,Tip,t),t);
            public Vector2 Heading => (Tip-Control).normalized;
        }

        // A four-sided receipt drops vertically. A named move already has
        // its own travelling seal, so it keeps only the colored wakes.
        void RivalFlight(HitBeat beat,MaterialHit kind,Vector2 from,Vector2 point)
        {
            var h=beat.Hit;
            if(kind==MaterialHit.None || beat.Motion>=4 || feedback==0) return;
            bool fare=IsFareOrScratch(h);
            if(ClauseHit(h) || NightScratch.Is(h.Source-1)) return;
            bool stamped=MoveArt(h)>=0 || (Street && Trip.Crossing.Matches(h));
            float travel=beat.FlightProgress;
            float alpha=1-Smooth(beat.Motion/4);
            if(fare) from=point+Vector2.down*Mathf.Clamp(point.y-176,0,174);
            float bow=fare?0:PathBend(beat,from,point);
            var trail=new FlightTrail(from,point,bow,travel,alpha*(fare?.81f:.92f));
            LightTrail(trail,SparkColors.For(RivalImpact.First+(int)kind),alpha);
            var tail=trail.Tail;
            var bend=trail.Control;
            var end=trail.Tip;
            var head=trail.Heading;
            if(head.sqrMagnitude<.01f) head=Vector2.right;
            int paint=RivalImpact.Paint[(int)kind],highlight=RivalImpact.Light[(int)kind];
            float width=(feedback==2?17:11)*beat.Power;
            ui.Stroke(tail,bend,end,width+4,Ink,alpha);
            ui.Stroke(tail,bend,end,width,paint,alpha);
            ui.Stroke(tail,bend,end,width*.55f,highlight,alpha);
            if(feedback==2 && !fare) {
                var v=Behind(head)*alpha;
                float offset=kind==MaterialHit.Steel?9:kind==MaterialHit.Wind?44:22;
                for(int j=-1;j<=1;j+=2)
                    ui.Stroke(tail+v*(j*8),bend+v*(j*offset),end+v*(j*6),4,Milk,alpha*.73f);
            }
            if(stamped || beat.Landed) return;
            float size=(beat.Heavy?101:79)*(feedback==2?1:.8f);
            ui.RivalMissile(kind,end,fare?Vector2.right:head,size,travel,alpha);
        }

        void StrikeContact(HitBeat beat,Vector2 point,Vector2 push)
        {
            var h=beat.Hit;
            var b=Body(h.To);
            int style=ImpactInk(beat);
            if(h.Partner>=0 && h.To<0) DuoBurst(beat,point);
            PrintContact(beat,point,push,true);
            if(!ShowingHistory) Number(beat,b,push,style,point);
        }

        float PathBend(HitBeat beat,Vector2 from,Vector2 point,bool assist=false)
        {
            float distance=Vector2.Distance(from,point);
            if(beat.Hit.Delta>=0) return Mathf.Min(174,distance*.58f);
            float bow=Mathf.Min(83,distance*.18f);
            int verb=assist?beat.Hit.PartnerVerb:beat.Hit.Verb;
            if(verb==7) bow*=.16f;
            if(verb==8) bow=Mathf.Min(188,distance*.43f);
            if(assist && verb!=8) bow=-bow;
            // A misfire crossing the ring should pass above or below the rival's face.
            if(beat.Hit.From>=0 && beat.Hit.To>=0 && (from.x-OpponentX)*(point.x-OpponentX)<0) {
                float over=Mathf.InverseLerp(from.x,point.x,OpponentX);
                float pathY=Mathf.Lerp(from.y,point.y,over);
                if(!assist && CounterKick(beat.Hit) && over>.16f && over<.84f) {
                    // Give the chevrons room beyond the central podium.
                    // Solve the vertical bend at the actual crossing point.
                    float span=2*over*(1-over);
                    float top=Mathf.Max(213,OpponentY-cast[BossSlot].Size-44);
                    float bottom=OpponentY+68;
                    return pathY<(top+bottom)*.5f?
                        Mathf.Clamp((pathY-top)/span,0,210):
                        Mathf.Clamp((pathY-bottom)/span,-270,0);
                }
                if(pathY>316 && pathY<485) bow=-Mathf.Min(255,2*(485-pathY));
            }
            return bow;
        }

        // Only the reflex stamp. Other reactions, even from the same
        // player, must keep their own weapon and the correct polarity.
        bool CounterKick(Impact h) => feedback==2 && !ShowingHistory && !OnNight &&
            h!=null && h.Cause==0 && h.Order>0 && h.From>=0 && h.Delta<0;

        // A striped bumper compresses along the existing arc. The tines
        // always point down the tangent, including a cross-up or a short hop.
        void ReturnFlight(FlightTrail trail,int style,float fade,float motion)
        {
            var root=trail.Tail;
            var tip=trail.Tip;
            float length=(tip-root).magnitude;
            float size=Mathf.Min(1,length/150f)*fade;
            if(size<.035f) return;
#if FESTIVAL_PROBE
            counterWidth=19*size;
            if((root.x-OpponentX)*(tip.x-OpponentX)<0)
                counterCrossing=trail.At(Mathf.InverseLerp(root.x,tip.x,OpponentX)).y;
#endif
            float width=19*size;
            ui.Stroke(root,trail.Control,tip,width+6*size,Ink,fade);
            ui.Stroke(root,trail.Control,tip,width,Stain[style],fade);
            ui.Stroke(root,trail.Control,tip,width*.55f,Spark[style],fade);
            ui.Stroke(root,trail.Control,tip,width*.21f,Milk,fade);
            int arrows=length>=360?3:length>=190?2:1;
            for(int i=0;i<arrows;i++) {
                float t=Mathf.Lerp(.19f,.79f,(i+1f)/(arrows+1))+.14f*Smooth(motion/2);
                var p=trail.At(t);
                var forward=Vector2.Lerp(trail.Control-root,tip-trail.Control,t).normalized;
                var normal=Behind(forward);
                if(forward.sqrMagnitude<.3f) continue;
                float scale=size*(1+.21f*i);
                var peak=p+forward*(12*scale);
                var edge=p-forward*(12*scale);
                var wing=normal*(19*scale);
                ui.Line(edge-wing,peak,15*scale,Ink,fade);
                ui.Line(edge+wing,peak,15*scale,Ink,fade);
                int bright=i==arrows-1?Sun:Milk;
                ui.Line(edge-wing,peak,8*scale,bright,fade);
                ui.Line(edge+wing,peak,8*scale,bright,fade);
            }
        }

        void SendStrike(HitBeat beat,int style,Vector2 from,Vector2 point,Vector2 push,bool assist=false)
        {
            float power=beat.Power,travel=beat.FlightProgress;
            float fade=1-Smooth(beat.Motion/4);
            float curve=PathBend(beat,from,point,assist);
            var trail=new FlightTrail(from,point,curve,travel,fade);
            LightTrail(trail,SparkColors.For(style),fade);
            if(!assist && CounterKick(beat.Hit)) {
                ReturnFlight(trail,style,fade,beat.Motion);
                return;
            }
            Vector2 end=trail.Tip;
            Vector2 dir=Behind(push)*fade;
            from=trail.Tail;
            if(style==6) {
                // Three claws cross the target, parallel to the fall of the tiger's paw.
                var down=new Vector2(push.x>0?1:-1,1.23f).normalized;
                for(int i=-1;i<=1;i++) {
                    Vector2 tip=end+Behind(down)*i*22;
                    Slash(tip-down*103,tip+push*31,tip+down*49,22,style,fade);
                }
            } else {
                int verb=assist?beat.Hit.PartnerVerb:beat.Hit.Verb;
                var mid=trail.Control;
                Slash(from,mid,end,(style==3?18:29)*power,style,fade);
                if(verb==7 && feedback>0) for(int i=-1;i<=1;i+=2)
                    ui.Stroke(from+dir*i*27,mid+dir*i*19,end+dir*i*8,6,Spark[style],fade*.86f);
                if(verb==8 && feedback>0 && beat.Landed) {
                    float r=44+Smooth(beat.Motion/4)*152;
                    ui.Oval(point.x,point.y,r,r*.26f,Ink,9,fade);
                    ui.Oval(point.x,point.y,r,r*.26f,Sun,5,fade);
                }
                if(style==1) {
                    for(int i=0;i<3;i++) {
                        float u=.3f+i*.29f;
                        Vector2 p=trail.At(u);
                        float r=(40+i*19)*power;
                        ui.Oval(p.x,p.y,r,r,Ink,8,fade);
                        ui.Oval(p.x,p.y,r,r,Spark[style],5,fade);
                    }
                } else if(style==4 && travel<1) {
                    ui.Prop(ParkProp.Token,end,71,71,feedback>0?travel*170:0);
                } else if(style==5 && travel<1) {
                    ui.Prop(ParkProp.Vinyl,end,76,76,feedback>0?-travel*270:0);
                } else if(style==2 || style==3) {
                    for(int i=-1;i<=1;i+=2)
                        ui.Stroke(from+dir*i*19,mid+dir*i*47,end+dir*i*12,9,White,fade);
                    if(style==2 && travel<1 && feedback>0) for(int i=0;i<3;i++) {
                        float u=1-.23f*i;
                        var p=trail.At(u);
                        float w=i==0?40:29;
                        ui.Prop(ParkProp.Kernel,p,w,w,travel*220+i*56,fade);
                    }
                }
            }
        }


        bool SealHit(Impact h) => !OnNight && h!=null && h.From>=0 && Technique.IsSeal(h.Cause);

        // Centre of each reaction face on its own sheet, before trimming.
        static readonly Vector2[] FlinchFaces={
            new Vector2(907,840),new Vector2(884,818),new Vector2(884,847),new Vector2(884,769)
        };
        static readonly Vector2[] CrumpleFaces={
            new Vector2(416,271),new Vector2(1028,283),new Vector2(401,877),new Vector2(916,854)
        };
        static readonly Vector2[] SquashFaces={
            new Vector2(221,417),new Vector2(899,449),new Vector2(280,1115),new Vector2(932,880)
        };
        static readonly Vector2[] RivalFaces={
            new Vector2(270,143),new Vector2(887,166),new Vector2(316,833),new Vector2(902,903)
        };

        Vector2 RivalEdge(HitBeat beat,Figure f,float size,ref Vector2 point)
        {
            if(f.Pose!=3 || game.Night!=null) return default;
            RivalDrawing(beat,ref f,out string atlas,out int cell);
            var map=new PoseMap(f,PoseFrame.At(atlas,cell),!f.Left,f.Size);
            var center=atlas=="RivalSquash"?SquashFaces[cell]:
                atlas=="Plush"?new Vector2(296,815):RivalFaces[cell];
            var face=f.Ground-Vector2.up*f.Lift+map.Offset(center);
            return ClearFace(face,.169f*f.Size,size,ref point);
        }

        static Vector2 FaceEdge(Figure f,int hero,float size,ref Vector2 point)
        {
            if(f.Pose!=3) return default;
            var center=f.Drawing==PoseFrame.Crumple?CrumpleFaces[hero]:FlinchFaces[hero];
            Vector2 face=f.Ground-Vector2.up*f.Lift+new PoseMap(f,hero).Offset(center);
            return ClearFace(face,.115f*f.Size,size,ref point);
        }

        static Vector2 ClearFace(Vector2 face,float radius,float size,ref Vector2 point)
        {
            var toward=face-point;
            float distance=toward.magnitude;
            if(distance>=radius+100*size) return default;
            var axis=distance<.01f?Vector2.down:toward/distance;
            // Keep the bright centre intact even on a very small self-hit.
            float clearance=distance-radius,core=24*size;
            if(clearance<core) point-=axis*(core-clearance);
            return axis*Mathf.Max(clearance,core);
        }

        // A photo and its live contact use the same ticket. Equipment
        // activations and partner moves keep their own artwork.
        bool PlainGesture(Impact h) => h.From>=0 && h.Cause==Technique.Basic && h.Order==0 &&
            h.Partner<0 && (uint)(h.Verb-5)<4 && ActivePart(h)<0;
        int ContactGesture(Impact h,int style) => feedback>0 && style<4 && PlainGesture(h)?h.Verb:0;

        void PrintContact(HitBeat beat,Vector2 point,Vector2 push,bool front)
        {
            var h=beat.Hit;
            if(h.Delta==0 || ShowingHistory || (h.Cause==Technique.Overtime && !front)) return;
            bool heal=h.Delta>0;
            bool simple=feedback<2;
            if(!front && (simple || h.Partner>=0)) return;
            float duration=front?(heal?6.2f:beat.Heavy?4.7f:3.85f):(heal?9:beat.Heavy?8.25f:6.2f);
            float life=beat.Motion/duration;
            if(life>=1) return;
            float fade=1-Smooth((life-.38f)/.62f);
            int style=heal?h.To<0?8:7:h.Cause==Technique.Overtime?
                VerdictOf(h)==BlackTicket.Fired?0:2:ImpactInk(beat);
            // On heavy street hits the large silhouette replaces the rear
            // ring of puffs, arcs or bolts. Keep the contact flash on top.
            if(!front && stageLights!=null && beat.Heavy && style>=RivalImpact.First) return;
            float size=heal?.97f:.47f+.63f*beat.Power;
            if(front) {
                if(heal) {
                    var recipient=Body(h.To);
                    // Screen y grows downwards. Keep the cross beside the
                    // waist even for a tiny unit, below the reaction pose.
                    size=Mathf.Min(h.To<0 && !Street?.77f:.62f,recipient.Size*.15f/42);
                    float side=recipient.Ground.x<800?1:-1;
                    point=recipient.Chest+new Vector2(side*.24f,.13f)*recipient.Size;
                } else if(Street || h.To>=0) size=Mathf.Min(size*.83f,.74f);
                if(h.Partner>=0) size*=.65f;
                if(!heal && !simple) {
                    // The contact ink shrinks inside the pause. Let the
                    // expression read while the outer sheet is still moving.
                    size*=1-.26f*Smooth(beat.ContactAge/.91f);
                    fade*=1-.21f*Smooth(beat.ContactAge/1.24f);
                }
            } else {
                int code=PartSource(h);
                if(SealHit(h)) {
                    style=DuoArt.FirstSeal+h.Cause;
                    // Recovery follows the recipient. A projectile's glancing contact
                    // can sit a whole shoulder away and bury one of the two symbols.
                    if(heal) point=Body(h.To).Chest;
                    size=heal?.88f:beat.Heavy?1.02f:.86f;
#if FESTIVAL_PROBE
                    printedSeal=h.Cause;
#endif
                } else if(code>=0) {
                    style=PartImpact.First+code;
                    size=Mathf.Clamp(size,.82f,PartImpact.Special(code)?1.12f:.96f);
#if FESTIVAL_PROBE
                    shownPart=code;
#endif
                } else if(!heal && beat.Heavy) size*=1.04f;
            }
            if(simple) {
                size*=feedback==0?.55f:.79f;
                if(feedback==0) life=0;
            }
            if(push.sqrMagnitude<.01f) push=Vector2.right;
            int verb=ContactGesture(h,style);
            Vector2 edge=default;
            if(front && !heal) {
                if(h.To>=0) edge=FaceEdge(Body(h.To),Weapon(h.To),size,ref point);
                else if(!simple) edge=RivalEdge(beat,Body(h.To),size,ref point);
            }
#if FESTIVAL_PROBE
            if(front && !heal && fade>.2f) sparkSample=(style,point,push,size,life,edge,verb);
            if(measuringSpark) return;
            if(front && heal) {
                float radius=42*size*(1-life*life);
                healSymbol=new Rect(point.x-radius,point.y-radius,radius*2,radius*2);
            }
#endif
            // Name tags draw after the camera is reset. Reserve only the
            // bright print and, for a kick or a claw, the long centre cut.
            if(fade>.2f) {
                var center=point+ui.ArenaOffset;
                if(front) {
                    float r=(heal?42:79)*size+3;
                    contactPrint=new Rect(center.x-r,center.y-r,2*r,2*r);
                } else if(verb==0 && (style==3 || style==6))
                    slashPrint=DuoArt.CutBounds(center,push,style==6,life*(2-life),size);
            }
            ui.Contact(style,point,push,size,life,fade,front,edge,verb);
        }

        // Pull the ribbon into the receiver. Keep the same curve as it
        // shortens, so neither end flicks back across the next actor.
        // A teammate can stand much closer to the middle than the other
        // teammate. Put the apex over the rival, not halfway between players.
        static Vector2 HealBend(Vector2 from,Vector2 to,float rise,float size,bool low)
        {
            Vector2 original=Vector2.down*rise;
            if((from.x-OpponentX)*(to.x-OpponentX)>=0) return original;
            float clear=OpponentY-size-76;
            low|=clear<211; // The tall finalist leaves too little room above.
            float y=low?Mathf.Max(OpponentY+108,Mathf.Max(from.y,to.y)+9):
                Mathf.Min(clear,Mathf.Min(from.y,to.y)-5);
            // Solve the quadratic with an extremum at y. Clamp the horizontal
            // control to the segment so that a short pass never doubles back.
            float a=Mathf.Sqrt(Mathf.Abs(from.y-y)),b=Mathf.Sqrt(Mathf.Abs(to.y-y));
            float t=Mathf.Clamp(a/(a+b),.18f,.82f),u=1-t;
            float x=(OpponentX-u*u*from.x-t*t*to.x)/(2*t*u);
            x=Mathf.Clamp(x,Mathf.Min(from.x,to.x),Mathf.Max(from.x,to.x));
            var bend=new Vector2(x,y+(low?1:-1)*a*b)-(from+to)*.5f;
            float gap=Mathf.Min(Mathf.Abs(from.x-OpponentX),Mathf.Abs(to.x-OpponentX));
            return Vector2.Lerp(original,bend,Smooth((gap-20)/110));
        }

        void CandyTrail(HitBeat beat,Vector2 from,Vector2 to,int sender,bool assist=false)
        {
            float age=beat.Age;
            float fade=1-Smooth((age-3)/4);
            if(fade<=0) return;
            if(sender==beat.Hit.To) {
                if(beat.Landed) Cross(to.x+61,to.y-47-(feedback>0?age*5:0),fade,beat.Hit.To<0);
                return;
            }
            float distance=Vector2.Distance(from,to);
            float arc=Mathf.Min(87,distance*.29f);
            float travel=beat.FlightProgress;
            float taken=feedback>0?Smooth((age-1)/6):0;
            Vector2 bend=Vector2.down*(2*arc);
            int receiver=beat.Hit.To;
            if(!OnNight && sender>=0 && receiver>=0) {
                bool low=game.Players[sender].Y+game.Players[receiver].Y>2*OpponentY+70;
                bend=HealBend(from,to,2*arc,cast[BossSlot].Size,low);
            }
            var ribbon=new FlightTrail(from,to,bend,travel,1-taken);
            LightTrail(ribbon,SparkColors.For(beat.Landed && receiver>=0?7:8),fade);
#if FESTIVAL_PROBE
            if(!assist && beat.Landed && (from.x-OpponentX)*(to.x-OpponentX)<0)
                healCrossing=AtRival(ribbon);
#endif
            float width=(assist?14:18)*(1-.52f*taken);
            int tint=beat.Landed && beat.Hit.To>=0?0x18e1b4:0xfa2673;
            if(feedback==2) ui.Stroke(ribbon.Tail,ribbon.Control,ribbon.Tip,width+5,Ink,.86f*fade);
            ui.Stroke(ribbon.Tail,ribbon.Control,ribbon.Tip,width,tint,fade);
            ui.Stroke(ribbon.Tail,ribbon.Control,ribbon.Tip,width*.32f,Milk,fade);
            if(distance<61 || travel<=0) return;

            // Ordinary heals carry the same candy in either mode. An item,
            // tape or special action already has its own projectile.
            var h=beat.Hit;
            bool flying=!assist && !beat.Landed && feedback>0 && (!OnNight ||
                h.From>=0 && h.Source<=0 && h.Tape<=0 && !ClauseHit(h) && !BroadcastHit(h) && !HasPair(h));
            if(flying) {
                float diameter=Mathf.Min(feedback==2?112:82,distance*.62f);
                float spin=(from.x<to.x?1:-1)*(travel-.5f)*(feedback==2?89:26);
                ui.Prop(ParkProp.StarCandy,ribbon.Tip,diameter,diameter,spin);
#if FESTIVAL_PROBE
                candyInAir=beat.Hit.At;
#endif
            }
            float span=distance*travel*(1-taken);
            int count=feedback<2?1:Mathf.Clamp((int)(distance/137),1,beat.Hit.Partner>=0?2:4);
            float space=span/count;
            if(space<36) return;
            for(int i=0;i<count;i++) {
                float t=(i+.47f)/count;
                if(flying && (1-t)*span<75) break;
                Vector2 p=ribbon.At(t);
                float r=Mathf.Min(assist?14:20,space*.165f);
                ui.Art("Broadcast",1,p.x-r,p.y-r,2*r,2*r,false,fade,feedback>0?10*i+age*5:0);
                if(beat.Landed && space>134 && i+1<count && feedback==2 && !assist) {
                    Vector2 cross=ribbon.At(t+.35f/count);
                    Cross(cross.x,cross.y+28,fade,beat.Hit.To<0);
                }
            }
        }

        Rect numberRect,contactPrint,slashPrint;
        int numberAt=-1;
        bool splitBelow;
        float numberSide,numberRise;

        // Leave the victim and nearby players' faces visible. Pick a side once at
        // contact so the figure stays on that side through knockback and recovery.
        float Crowd(float x,float y,int victim,float width)
        {
            float cost=0;
            for(int i=Street?-Trip.Units:-1;i<game.Count;i++) {
                if(Street && i<0 && (visibleUnits&(1<<(-1-i)))==0) continue;
                var actor=cast[i<0?BossSlot-1-i:i];
                var offset=actor.Chest-new Vector2(x,y);
                float dx=actor.Size*.4f+width-Mathf.Abs(offset.x);
                float dy=actor.Size*.39f+56-Mathf.Abs(offset.y);
                if(dx>0 && dy>0) cost+=dx*dy*(i==(victim<0?-1-contactUnit:victim)?2:1);
            }
            return cost;
        }

        void Number(HitBeat beat,Figure b,Vector2 push,int style,Vector2 point)
        {
            var h=beat.Hit;
            bool boss=h.To<0;
            float age=beat.ContactAge;
            // The last signed value is still the focus when the landing
            // mark opens. Let it clear with the debris before rewinding.
            float fade=beat.Thrown && !Street?1-Smooth((age-10.8f)/3.2f):1-Smooth((age-8)/6);
            float y=b.Chest.y-(boss?b.Size*.25f:0)-37*Smooth(age/8);
            bool mistake=h.Blunder && !boss && h.Cause!=Technique.Overtime;
            bool shout=(beat.Heavy || mistake) && h.Order==0;
            // A finishing launch already provides the vertical motion. Use
            // the trailing shoulder rather than the path towards the rail.
            bool launch=beat.Thrown && !Street;
            if(launch) y=b.Chest.y-(boss?18:0)+(shout?18:0);
            y=Mathf.Clamp(y,shout?(boss?242:255):boss?195:214,679);
            int stamp=h.At*2+(beat.Recap?1:0);
            float radius=b.Size*.49f+(h.Delta==0?79:beat.Heavy?48:40);
            if(OnNight && IsFareOrScratch(h)) radius+=28;
            bool fresh=stamp!=numberAt;
            if(fresh && launch) {
                numberAt=stamp;
                numberSide=b.Left?-1:1;
                numberRise=0;
            } else if(fresh) {
                numberAt=stamp;
                float preferred=boss?(beat.Damaging?Mathf.Sign(push.x):1):(b.Ground.x<800?-1:1);
                float best=float.MaxValue;
                // The dry badge is wider than a signed number. At the edge of
                // the arena it may need to rise above a neighbouring face.
                int rows=h.Delta==0?4:1;
                for(int i=0;i<rows;i++) {
                    float row=Mathf.Clamp(y+(i==0?0:i==1?-62:i==2?61:-120),207,643);
                    float span=h.Delta==0?74:53;
                    float left=Crowd(Mathf.Max(90,b.Ground.x-radius),row,h.To,span);
                    float right=Crowd(Mathf.Min(1510,b.Ground.x+radius),row,h.To,span);
                    float cost=Mathf.Min(left,right)+i*480;
                    if(cost>=best) continue;
                    best=cost;
                    numberSide=Mathf.Abs(left-right)<180?preferred:left<right?-1:1;
                    numberRise=i==0?0:row-y;
                }
            }
            if(h.Delta==0) y=Mathf.Clamp(y+numberRise,196,655);
            float side=numberSide;
            float x=Mathf.Clamp(b.Ground.x+side*radius,90,1510);
            // During a turn the upper strip already names the skill, including
            // whose action caused it. Keep this point for the actual change.
            bool detail=!TurnFight && (h.Order>0 || h.Cause==Technique.Coin || (OnNight && h.Source>0));
            Rect spark=default;
            // A finishing launch travels across the rail. Keep its stable
            // trailing label instead of reserving the spark at take-off.
            if(fresh && feedback==2 && beat.Damaging && !beat.Finisher) {
                float r=Mathf.Min(130,78+38*beat.Power);
                spark=new Rect(point.x-r,point.y-r,2*r,2*r);
                // A cleared toy can fly into the top strip. Reserve the
                // path above it at take-off so its number stays in sight.
                if(Street && boss && (clearedUnits&(1<<contactUnit))!=0) {
                    float lift=ToyLift(RivalImpact.Agent(Trip.UnitArt(contactUnit)));
                    spark.yMin=Mathf.Min(spark.yMin,GaugeBody(BossSlot+contactUnit).yMin-lift);
                }
            }
            PlaceImpactNumber(h.To,fresh,shout,detail,h.Delta==0,side,spark,launch,
                h.Partner>=0?slashPrint:default,ref x,ref y);
            bool compact=smallAmount;
            if(compact) detail=shout=false;
            float pop=feedback==0?0:Hop(Mathf.Clamp01((age+.72f)/3.65f))*(feedback==2?1:.46f);
            int size=Mathf.RoundToInt((beat.Heavy?61:47)+pop*14);
            if(compact) size=Mathf.RoundToInt(44+pop*7);
            float angle=!compact && beat.Heavy && feedback>0?side*(2+7*pop):0;
            bool spread=Street && Trip.Pack.Trail[beat.Index].Spill!=0;
            // A spread already has a black plate and several little tickets.
            // Do not cover those, a tiny crowded number, or a blocked hit.
            if(feedback==2 && beat.Heavy && !compact && !spread && PartSource(h)<0 &&
                !ShowingHistory && beat.Motion<6) {
                float release=Mathf.Clamp01(beat.Motion/4.5f);
                ui.HitStub(x,y,boss?Sun:Coral,release,angle,fade*(1-Smooth((beat.Motion-3.5f)/2.5f)));
#if FESTIVAL_PROBE
                punchedNumber=h;
                tornAt=release;
#endif
            }
            if(shout && beat.Motion<6) {
                int material=style-RivalImpact.First;
                string word=mistake?h.From==h.To && h.Partner<0?"자폭!":"오발!":h.Cause==Technique.Overtime?
                    BlackTicket.Ends(VerdictOf(h))?"쾅!":"땡!":material>=0?RivalImpact.Noise[material]:h.Partner>=0?"합!":h.Cause==Technique.Bite?"콱!":Letter[style];
                int tone=material>=0?RivalImpact.Light[material]:Spark[style];
                float opacity=1-Smooth(beat.Motion/6);
                if(mistake) {
                    // Stamp the returning ticket inside the space already reserved
                    // for the shout. The same duet still plays on the stage.
                    ui.Box(x-61,y-83,122,47,Ink,8,opacity,-5);
                    ui.Box(x-57,y-80,114,41,Coral,7,opacity,-5);
                    ui.Words(word,x-56,y-85,112,50,36,Ink,opacity:opacity,lettering:lettering,rotation:-5);
                } else ui.Words(word,x-73,y-86,146,65,50,tone,TextAnchor.MiddleCenter,3,
                    opacity,lettering:lettering,rotation:angle+6);
#if FESTIVAL_PROBE
                hitShout=ui.LastDropText;
#endif
            }
            string text=OnNight?StrikeValue(h):Caption(h).Amount;
            if(spread)
                text=Plus(Trip.Pack.Trail[beat.Index].MainChange(h.Delta));
            if(h.Delta==0) {
                var sign=ContactSignal(h);
                if(sign==FloorSignal.Stop && h.Blocked>0) text="방어 "+h.Blocked;
                NeutralBadge(sign,text,x,y,fade,age);
            }
            else {
                if(h.Delta>0 && h.Partner>=0)
                    ui.Oval(x,y,Mathf.Min(132,size*1.84f),size*1.21f,Ink,0,.88f*fade);
                float half=compact?57:77;
                bool part=PartSource(h)>=0;
                if(spread) {
                    // A yellow minus can disappear in the yellow stroke of a
                    // swing. Keep the main hit dark behind the digits, inverse
                    // to the small gold tickets. Stay inside the reserved slot.
                    float width=Mathf.Min(compact?110:132,size*(.57f*text.Length+.66f));
                    float height=Mathf.Min(76,size*1.16f);
                    ui.Box(x-width*.5f,y-height*.5f,width,height,Ink,7,fade);
#if FESTIVAL_PROBE
                    directPlate=new Rect(x-width*.5f,y-height*.5f,width,height);
#endif
                } else if(part || beat.Thrown && feedback==2 && beat.FloorAge> -1.5f) {
                    // Keep signed values readable against the moving parts and
                    // flying tokens. Reuse the space reserved for the number.
                    float width=Mathf.Min(compact?110:132,size*(.57f*text.Length+.64f));
                    float opacity=fade*(part?.87f:Smooth((beat.FloorAge+1.5f)/1.5f)*.92f);
                    ui.Box(x-width*.5f,y-.545f*size,width,1.09f*size,Ink,9,opacity,angle);
#if FESTIVAL_PROBE
                    if(beat.Thrown && !boss && opacity>.5f) floorDigits=h;
#endif
                }
                ui.Words(text,x-half,y-48,2*half,96,size,h.Delta<0?(boss?Sun:0xff866e):boss?DuoArt.RivalCandy:0xafff55,
                    TextAnchor.MiddleCenter,4,fade,rotation:angle);
#if FESTIVAL_PROBE
                if(spread) directDigits=ui.LastDropText;
                gaugeDigits=ui.LastDropText;
#endif
            }
            float halfWidth=detail?89:h.Delta==0?72:68;
            float halfHeight=CompactHalfHeight(h.To);
            numberRect=compact && h.Delta!=0?new Rect(x-57,y-halfHeight,114,2*halfHeight):
                Rect.MinMaxRect(x-halfWidth,y-(shout?86:45),x+halfWidth,y+(detail?69:40));
            if(fresh && h.Double) {
                // Do not swap sides as the number rises with the recoil.
                splitBelow=numberRect.yMax<566 && (numberRect.yMin<320 || numberRect.center.y<=point.y+35);
            }
            if(beat.Damaging) {
                // Reserve the printed digits, not the whole layout slot,
                // so a short strike still reaches the character's shoulder.
                var letters=numberRect;
                if(!shout && !detail) {
                    float w=Mathf.Min(numberRect.width*.5f,size*.34f*text.Length+6);
                    float top=Mathf.Min(size*.51f+4,numberRect.height*.5f);
                    letters=new Rect(x-w,y-top,2*w,2*top);
                }
                ui.ProtectNumber(letters);
            }
            if(detail) {
                bool seal=Technique.IsSeal(h.Cause);
                if(seal) ui.Seal(h.Cause,new Vector2(x-68,y+50),32,0,fade);
                ui.Words(OnNight?DamageLabel(h):h.Cause==Technique.Coin?(boss?"뒷면":"앞면"):Technique.Name(h.Cause),
                    seal?x-51:x-89,y+31,seal?138:178,40,21,Aqua,TextAnchor.MiddleCenter,3,fade);
            }
        }
    }
}
