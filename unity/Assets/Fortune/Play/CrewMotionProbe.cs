#if FESTIVAL_PROBE
using System.Collections;
using UnityEngine;

namespace Sillyeok
{
    public sealed partial class FestivalGame
    {
        Rect comicSpace;

        IEnumerator CheckCrewReactions()
        {
            var end=new WaitForEndOfFrame();
            int seen=0,held=0,quiet=0,returns=0,alone=0,flubs=0,heals=0,braced=0;
            nightMode=bossTrial=false; selected=0; feedback=2; shiftLevel=0;
            for(uint seed=1;seed<=12 && (seen!=7 || returns<8 || (flubs&heals&braced)!=15);seed++) {
                Practice(seed);
                displayAt=Clock+110;
                int guard=16000;
                while(game.Phase!=Phase.Result && --guard>0 && (seen!=7 || returns<8 || (flubs&heals&braced)!=15)) {
                    StepPractice(local);
                    if(!InFight || game.Picking || game.Latest==null) continue;
                    var turn=game.Turn;
                    var h=game.Latest;
                    int age=game.Now-h.At;
                    if(returns<8 && turn.Step==TurnStep.Landing && game.Now==turn.At+3) {
                        yield return end;
                        int still=0;
                        for(int i=0;i<game.Count;i++) {
                            var row=game.Players[i];
                            if(row.StartX!=row.X || row.StartY!=row.Y || h.From==i || h.Partner==i || h.To==i) continue;
                            var f=cast[i];
                            CheckThat(f.Pose==0 && Mathf.Abs(f.Lift)<.1f && Mathf.Abs(f.Tilt)<.1f,
                                "stationary bystander "+i+" pose="+f.Pose+" lift="+f.Lift);
                            still++;
                        }
                        if(still>0 && returns++==0) Shot("regroup-still");
                        alone+=still;
                    }
                    if(age==8 || age==10) {
                        var beat=new HitBeat(game,game.Now);
                        int target=h.To<0?0:1<<game.Players[h.To].Hero;
                        if(h.Delta<0 && target!=0 && (braced&target)==0 && age==(beat.Heavy?10:8)) {
                            yield return end;
                            CheckThat(cast[h.To].Pose==PoseFrame.Brace,"brace on landing");
                            braced|=target;
                            Shot("brace-"+game.Players[h.To].Hero);
                        }
                        if(age==8 && h.Blunder && h.From!=h.To) {
                            int hero=game.Players[h.From].Hero,bit=1<<hero;
                            float wind=game.Between?200:game.TargetAt-game.PhaseTicks;
                            if(((h.To<0?heals:flubs)&bit)==0 && ShowSlip(beat,wind)) {
                                yield return end;
                                CheckThat(cast[h.From].Pose==(h.To<0?PoseFrame.Dismay:PoseFrame.Flub),"own reaction "+hero);
                                if(h.To<0) heals|=bit;
                                else flubs|=bit;
                                Shot((h.To<0?"wrong-":"flub-")+hero);
                            }
                        }
                    }
                    if(!h.Blunder || h.Partner>=0 || h.Order>0) continue;
                    int type=(int)SlipType(h),flag=1<<type;
                    if((seen&flag)!=0) continue;
                    if(age==1 || age==2) {
                        yield return end;
                        CheckThat(comicSpace.width==0,"no premature reaction "+type);
                        held++;
                    }
                    if(age!=8) continue;
                    yield return end;
                    if(comicSpace.width<=0) continue;
                    var block=comicSpace;
                    CheckThat(!block.Overlaps(numberRect) && block.xMin>=8 && block.yMin>=185 &&
                        block.xMax<=1592 && block.yMax<=728,"reaction reads above turn rack");
                    for(int i=0;i<game.Count;i++)
                        CheckThat(!block.Overlaps(nameplates[i]) && !block.Overlaps(PlayerBounds(i)),
                            "reaction misses names and faces "+i);
                    if(h.To!=h.From)
                        CheckThat(cast[h.From].Pose==(h.To<0?PoseFrame.Dismay:PoseFrame.Flub) &&
                            strokes[h.From]<0,"reaction belongs to the culprit "+type);
                    else CheckThat(cast[h.From].Pose==3 || cast[h.From].Pose==PoseFrame.Brace,
                        "self impact takes precedence");
                    Shot("oops"+type);
                    for(int setting=0;setting<=1;setting++) {
                        feedback=setting;
                        yield return end;
                        CheckThat(comicSpace.width==0 && game.Latest==h && visibleTurn.Hit(h.To),
                            "reduced reaction keeps the original hit");
                        if(h.To!=h.From)
                            CheckThat((cast[h.From].Pose==PoseFrame.Dismay || cast[h.From].Pose==PoseFrame.Flub)==(setting==1),
                                "skip expression when effects are off");
                        quiet++;
                    }
                    feedback=2;
                    seen|=flag;
                }
            }
            CheckThat((flubs&heals&braced)==15,"reaction coverage "+flubs+"/"+heals+"/"+braced);
            Debug.Log("FESTIVAL_CREW_FACES_OK flubs=4 heals=4 braced=4");
            CheckThat(seen==7 && quiet==6 && held>=6 && returns>=8 && alone>=8,
                "three blunders "+seen+" still="+returns+" frames="+held);
            Debug.Log("FESTIVAL_REACTIONS_OK mistakes=3 quiet=6 still="+alone+" turns="+returns+" held="+held);
        }

        int cordPair;
        float cordRelease,cordSize;

        // Use both captured endpoints. Reversing the second half must not
        // flip the bow; all its samples should retrace the prepared string.
        float CheckReturningCord(Vector2 a,Vector2 b)
        {
            float bend=CordBend(a,b,Body(-1).Size);
            var mid=(a+b)*.5f+Vector2.up*bend;
            float worst=0;
            for(int frame=0;frame<=16;frame++) {
                float t=frame/16f;
                var first=ReturningCord(a,b,bend,t);
                var second=ReturningCord(b,a,bend,t);
                for(int k=0;k<=4;k++) {
                    float u=k*.25f;
                    float s=.5f*u*(1-Smooth(t));
                    Vector2 Sample(float q) => Vector2.Lerp(Vector2.Lerp(a,mid,q),Vector2.Lerp(mid,b,q),q);
                    worst=Mathf.Max(worst,Vector2.Distance(first.At(u),Sample(s)));
                    worst=Mathf.Max(worst,Vector2.Distance(second.At(u),Sample(1-s)));
                }
            }
            return worst;
        }

        float CheckDuetVoices(Impact h,int first)
        {
            CheckThat(voice>first && voice-first<=Voices,"duet used available voices");
            AudioSource Find(int id,int seat)
            {
                for(int i=first;i<voice;i++) {
                    var player=cues[i%Voices];
                    if(player.clip!=tones[id]) continue;
                    CheckThat(Mathf.Abs(player.panStereo-StagePan(seat))<.001f,"duet pan "+id+" seat="+seat);
                    return player;
                }
                throw new System.InvalidOperationException("duet missing cue "+id);
            }
            if(h.To<0) Find(WrongMedicine,h.To);
            else {
                Find(ImpactCue(new HitBeat(game,game.Now)),h.To);
                if(h.From==h.To || h.Partner==h.To) Find(Mistake,h.From==h.To?h.Partner:h.From);
                else {
                    var lead=Find(MissLeadCue,h.From);
                    var reply=Find(MissReplyCue,h.Partner);
                    CheckThat(lead.pitch==reply.pitch && lead.volume==reply.volume &&
                        Mathf.Abs(lead.volume-EffectVolume*.79f)<.0001f,"duet keeps pitch, gain");
                    return Mathf.Abs(lead.panStereo-reply.panStereo);
                }
            }
            return 0;
        }

        // Exercise actual duets that hit a third player, either participant,
        // or heal the rival. Inspect the interval before the next wind-up.
        IEnumerator CheckDuetMiss()
        {
            var end=new WaitForEndOfFrame();
            int seen=0,stagger=0,early=0,states=0;
            int played=0;
            float spread=0;
            Impact firstFlinch=null;
            Impact line=null;
            int knots=0,rebounds=0,followed=0;
            void CheckReturn(int who,int tick)
            {
                var digits=numberRect;
                // The HUD has reset the offset by the time the frame can be read.
                digits.position+=arenaMotion;
                CheckThat(slashPrint.width>0 && digits.width>0 && !slashPrint.Overlaps(digits) &&
                    !slashPrint.Overlaps(numberRect),"return "+who+" at "+tick+" head "+slashPrint+" number "+digits);
                for(int seat=0;seat<game.Count;seat++)
                    CheckThat(!slashPrint.Overlaps(nameplates[seat]),"return avoids name "+who+"/"+seat);
            }
            int Answers() => cueCounts[MissLeadCue]+cueCounts[MissReplyCue]+cueCounts[Mistake]+cueCounts[WrongMedicine];
            nightMode=bossTrial=false; selected=0; feedback=2; shiftLevel=0;
            bool Flubs(int seat) => cast[seat].Pose==PoseFrame.Flub || cast[seat].Pose==PoseFrame.Dismay;
            for(uint seed=1;seed<=48 && seen!=15;seed++) {
                Practice(seed);
                displayAt=Clock+120;
                int limit=18000;
                while(game.Phase!=Phase.Result && --limit>0 && seen!=15) {
                    StepPractice(local);
                    var h=game.Latest;
                    if(!InFight || game.Picking || h==null || h.Partner<0 || !h.Blunder ||
                        h.Cause!=Technique.Duet || h.Order>0 || game.Turn.Kind!=Surprise.Normal) continue;
                    int who=h.To<0?3:h.To==h.From?1:h.To==h.Partner?2:0;
                    int flag=1<<who;
                    if((seen&flag)!=0) continue;
                    int at=game.Now-h.At;
                    if(at==0 && line==null && who==0) {
                        line=h;
                        int notes=Answers();
                        yield return end;
                        CheckThat(cordPair==DuoId(h.From,h.Partner) && cordRelease==0 && cordSize==94 &&
                            Answers()==notes && visibleTurn.Receiver< -1,"launch keeps the same badge");
                        Shot("release-pair");
                    }
                    if(at==1 || at==2) {
                        int first=voice,prior=Answers();
                        yield return end;
                        if(line==h) {
                            if(at==1) {
                                CheckThat(cordPair==DuoId(h.From,h.Partner) && Mathf.Abs(cordRelease-.5f)<.01f &&
                                    cordSize>0 && cordSize<94 && visibleTurn.Receiver< -1,"badge releases before contact");
                                Shot("release-mid");
                                for(int setting=1;setting>=0;setting--) {
                                    feedback=setting;
                                    yield return end;
                                    CheckThat(setting==1?cordSize==94 && cordPair>=0:cordSize==0 && cordPair<0,
                                        "quiet pair launch "+setting);
                                    Shot("release-quiet-"+setting);
                                }
                                feedback=2;
                            } else {
                                CheckThat(cordRelease<0 && cordSize==0 && cordPair<0,"launch clears before strike");
                                Shot("release-contact");
                            }
                            knots++;
                        }
                        if(at==2) {
                            spread=Mathf.Max(spread,CheckDuetVoices(h,first));
                            CheckThat(Answers()-prior==(who==0?2:1),"one answer per performer "+who);
                            played=Answers();
                            bool rebounded=who==1 || who==2;
                            if(rebounded) {
                                int hero=Weapon(h.To);
                                var result=(h.At,game.Team,game.Enemy,game.Roll);
                                CheckThat(loopHero==hero && loopTravel==1 && Vector2.Distance(loopPoint,sparkSample.origin)<25,
                                    "return belongs to struck partner "+who+" hero "+loopHero+" expected "+hero);
                                CheckReturn(who,at);
                                // A later action can interrupt the two flinches.
                                // Keep checking each hit, save the first one for each role.
                                if((rebounds&flag)==0) {
                                    Shot("return-duet-"+who);
                                    bool savedCamera=fixedCamera;
                                    CheckThat(savedCamera?arenaMotion==Vector2.zero:arenaMotion.sqrMagnitude>1,
                                        "read original duet camera "+who);
                                    fixedCamera=!savedCamera;
                                    yield return end;
                                    CheckReturn(who,at);
                                    CheckThat((savedCamera?arenaMotion.sqrMagnitude>1:arenaMotion==Vector2.zero) &&
                                        played==Answers(),"changing camera preserves duet contact "+who);
                                    fixedCamera=savedCamera;
                                }
                                for(int setting=1;setting>=0;setting--) {
                                    feedback=setting;
                                    yield return end;
                                    CheckThat((setting==1?loopHero==hero && loopTravel==1:loopHero<0) &&
                                        slashPrint.width==0 && result==(game.Latest.At,game.Team,game.Enemy,game.Roll) &&
                                        played==Answers(),"quiet duet return "+who+"/"+setting);
                                    if(who==1 && (rebounds&flag)==0) Shot("return-duet-quiet-"+setting);
                                }
                                feedback=2;
                                rebounds|=flag;
                            } else CheckThat(loopHero<0,"no self return for an uninvolved player or rival");
                        } else CheckThat(Answers()==prior && loopHero<0,"no early duet sounds or return arrow");
                        CheckThat(!Flubs(h.From) && !Flubs(h.Partner) && comicSpace.width==0,
                            "no duet regret before the contact pause "+who);
                        early|=flag;
                        continue;
                    }
                    if((who==1 || who==2) && at>=3 && at<=6) {
                        yield return end;
                        CheckThat(Answers()==played,"no second sound after duet contact");
                        CheckReturn(who,at);
                        if(at==6 && (followed&flag)==0) {
                            Shot("return-rise-"+who);
                            followed|=flag;
                        }
                        continue;
                    }
                    if(at!=10 && !(who==0 && at==8)) continue;
                    float wind=game.Between?200:game.TargetAt-game.PhaseTicks;
                    var beat=new HitBeat(game,game.Now);
                    if(!ShowSlip(beat,wind,h.From) || !ShowSlip(beat,wind,h.Partner)) continue;
                    if(at==8) {
                        yield return end;
                        CheckThat(Flubs(h.From) && !Flubs(h.Partner),"opener reacts first");
                        firstFlinch=h;
                        Shot("duet-flinch-first-"+(++stagger));
                        continue;
                    }
                    if(who==0) CheckThat(firstFlinch==h,"same pair, two reaction beats");
                    int team=game.Team,enemy=game.Enemy;
                    for(int level=2;level>=0;level--) {
                        feedback=level;
                        yield return end;
                        CheckThat(Answers()==played,"no repeated duet sounds "+who+"/"+level);
                        CheckThat(game.Latest==h && team==game.Team && enemy==game.Enemy &&
                            Flubs(h.From)==(level>0 && h.To!=h.From) &&
                            Flubs(h.Partner)==(level>0 && h.To!=h.Partner),
                            "each unhurt partner reacts "+who+"/"+level);
                        if(h.To>=0) {
                            CheckThat(!Flubs(h.To) && SlipType(h)==Slip.Friendly,"victim keeps their pose");
                            CheckStripLabel(hitText[2],"오발!");
                        } else if(level>0)
                            CheckThat(cast[h.From].Pose==PoseFrame.Dismay && cast[h.Partner].Pose==PoseFrame.Dismay,
                                "both regret a rival heal");
                        if(level<2) CheckThat(comicSpace.width==0,"quiet duet");
                        if(level==2) Shot("duet-flinch-"+who);
                        states++;
                    }
                    seen|=flag;
                    feedback=2;
                }
            }
            CheckThat(seen==15 && early==15 && stagger>0 && states==12,
                "all four duet misses seen="+seen+" early="+early+" stagger="+stagger);
            Debug.Log("FESTIVAL_DUET_MISS_OK roles=4 states=12 early=0 stagger=1");
            CheckThat(rebounds==6 && followed==6,"both duet roles take their own return");
            Debug.Log("FESTIVAL_DUET_RETURN_OK roles=2 quiet=4 through=6 early=0 repeated=0");
            CheckThat(knots==2,"both frames of the same pair");
            Debug.Log("FESTIVAL_CORD_RELEASE_OK start=1 middle=1 contact=1 quiet=2 early=0");
            CheckThat(spread>.01f,"distinct performer positions "+spread);
            Debug.Log("FESTIVAL_DUET_PAN_OK roles=4 early=0 repeat=0 spread="+spread);
        }

        // At eleven ticks the active hand is down and the back row has
        // reacted. The struck player must still be the only one falling.
        void CheckEndCast(bool won,bool slowMotion)
        {
            var h=game.Latest;
            CheckThat(new HitBeat(game,game.Now).Recap==slowMotion,"correct replay phase");
            int castCount=0;
            for(int seat=0;seat<game.Count;seat++) {
                var f=cast[seat];
                if(h.To==seat) { CheckThat(f.Pose==3,"protect the original knockback"); continue; }
                int hero=game.Players[seat].Hero;
                bool landing=won && hero==1 && f.Pose==5 && (slowMotion || feedback==0);
                CheckThat(f.Pose==(won?PoseFrame.Cheer:PoseFrame.Dismay) || landing,
                    "watching the finisher "+hero+"/"+f.Pose+" age "+(game.Now-h.At)+" level "+feedback);
                CheckThat(strokes[seat]<0 && f.Step==0,"no extra impact");
                if(feedback==0)
                    CheckThat(f.Lift==0 && f.Tilt==0,"still pose");
                castCount++;
            }
            CheckThat(castCount==game.Count-(h.To>=0?1:0),"all onlookers");
        }

        // Run the entire recoil curve between live frames, including the
        // interval after the heel has landed but before the next action.
        void CheckRecoveryCurve(Impact h)
        {
            int previous=feedback;
            for(int level=0;level<3;level++) {
                feedback=level;
                bool braced=false,stood=false;
                float freeze=new HitBeat(game,h.At+HitBeat.Flight).Freeze;
                for(int k=0;k<=40;k++) {
                    var beat=new HitBeat(game,h.At+HitBeat.Flight+freeze+.2f*k);
                    var body=new Figure { Pose=3,Size=142,Ground=new Vector2(493,531) };
                    Flinch(ref body,beat,Vector2.right);
                    CheckThat(beat.Hit==h && !beat.Finisher,"ordinary recoil");
                    if(beat.Motion<beat.Footfall) CheckThat(body.Pose==3,"knocked back before touchdown");
                    else {
                        CheckThat(body.Pose!=3 && body.Pose!=4 && (!stood || body.Pose==0),
                            "no second fall or attack during recovery");
                        braced|=body.Pose==PoseFrame.Brace;
                        stood|=body.Pose==0;
                    }
                }
                CheckThat(stood && braced==(level>0),"stand after one crouch");
            }
            feedback=previous;
        }

        void CheckPoseMap()
        {
            int count=0;
            foreach(int hero in new[]{0,1,2,3})
            foreach(int pose in new[]{0,4,2,5,PoseFrame.Cheer,PoseFrame.Dismay,PoseFrame.Flub,PoseFrame.Brace,
                PoseFrame.Drive,PoseFrame.Smash,PoseFrame.Crumple})
            foreach(int degrees in new[]{-12,8})
            foreach(bool left in new[]{true,false})
            foreach(float size in new[]{95f,124f,172f}) {
                var f=new Figure { Ground=new Vector2(800,466),Left=left,Tilt=degrees,Pose=pose,Size=size };
                var map=new PoseMap(f,hero);
                var marks=Marks(hero,pose);
                var crop=PoseFrame.At(PoseFrame.CrewSheet(hero,pose),PoseFrame.CrewCell(hero,pose));
                bool flip=hero==3 && pose==0?!left:left;
                float scale=size*PoseFrame.PrintScale(hero,pose)/PoseFrame.Cell;
                var center=new Vector2((crop.Left+crop.Right)*.5f,(crop.Top+crop.Bottom)*.5f);
                Vector2 CanvasPoint(Vector2 pixel)
                {
                    var delta=(pixel-center)*scale;
                    var rotated=Quaternion.Euler(0,0,degrees)*new Vector3(flip?-delta.x:delta.x,-delta.y);
                    return f.Ground+new Vector2(rotated.x,-rotated.y-f.Lift+(center.y-crop.Ground)*scale);
                }
                foreach(var mark in new[]{marks.Back,marks.Front,marks.Tip})
                    CheckThat(mark.x>=crop.Left && mark.x<=crop.Right && mark.y>=crop.Top && mark.y<=crop.Bottom,
                        "pose anchor on drawing "+hero+"/"+pose);
                PlantFoot(ref f,hero);
                var foot=CanvasPoint(marks.Back).y>=CanvasPoint(marks.Front).y?marks.Back:marks.Front;
                var actual=CanvasPoint(foot);
                CheckThat(Mathf.Abs(actual.y-466)<.01f && Mathf.Abs(actual.x-800-map.FlatX(foot))<.01f,
                    "shoe planted "+hero+"/"+pose);
                CheckThat(Vector2.Distance(CanvasPoint(marks.Tip),WeaponPoint(f,hero))<.01f,"prop tip matches print");
                count++;
            }
            Debug.Log("FESTIVAL_FOOTING_OK poses="+count);
        }

        // Use each employee's own natural counter. Compare the last instant
        // of the old hit to the prepared pose before allowing the new shot.
        IEnumerator CheckShortReturns()
        {
            var end=new WaitForEndOfFrame();
            int seen=0,samples=0;
            nightMode=bossTrial=false; selected=0; feedback=2; shiftLevel=0;
            for(uint seed=1;seed<=22 && seen!=15;seed++) {
                Practice(seed);
                displayAt=Clock+120;
                int limit=18000;
                while(game.Phase!=Phase.Result && --limit>0 && seen!=15) {
                    StepPractice(local);
                    var h=game.Latest;
                    if(!InFight || h==null || h.At!=game.Now || h.To<0 || h.To!=game.Actor ||
                        h.Delta>=0 || game.TargetAt-game.PhaseTicks!=10 || !new HitBeat(game,game.Now).QuickReturn) continue;
                    int hero=game.Players[h.To].Hero;
                    if((seen&(1<<hero))!=0) continue;
                    Rect answer=default;
                    int answeredAt=0;
                    for(int j=1;j<=9;j++) {
                        StepPractice(local);
                        if(j!=2 && j!=6 && j!=9) continue;
                        yield return end;
                        CheckThat(game.Latest==h && cast[h.To].Pose==(j==9?PoseFrame.Brace:3),
                            "one recoil, then feet planted "+hero+"/"+j);
                        if(seen==0) {
                            var f=game.Players[h.From];
                            var line=balloons[h.From];
                            if(j==6) { answer=line; answeredAt=f.CheerAt; }
                            if(j==9) CheckThat(answeredAt==f.CheerAt && answer.width>0 && line.width>0 &&
                                Vector2.Distance(answer.center,line.center)<55,
                                "apology stays with the attacker through recovery "+answer+" "+line);
                            Shot("counter-"+j);
                        }
                    }
                    int roll=game.Roll,now=game.Now;
                    for(int level=0;level<3;level++) {
                        feedback=level;
                        float at=now+1;
                        var beat=new HitBeat(game,at);
                        StageCast(beat,at,0);
                        var loaded=cast[h.To];
                        PoseExchange(beat,at,0,out _,out _,out _);
                        var f=cast[h.To];
                        CheckThat(loaded.Pose==4 && f.Pose==loaded.Pose && f.Left==loaded.Left &&
                            Vector2.Distance(f.Ground,loaded.Ground)<.01f && Mathf.Abs(f.Tilt-loaded.Tilt)<.01f &&
                            Mathf.Abs(f.Lift-loaded.Lift)<.01f && game.Roll==roll && game.Now==now,
                            "counter ready before next launch "+hero+"/"+level);
                        samples++;
                    }
                    feedback=2;
                    StepPractice(local);
                    yield return end;
                    CheckThat(game.Latest!=h && game.Latest.From==h.To && game.Latest.At==now+1 &&
                        !visibleTurn.Hit(h.To) && cast[h.To].Pose==4,"counter launches in place "+hero);
                    if(seen==0) Shot("counter-reply");
                    seen|=1<<hero;
                }
            }
            CheckThat(seen==15 && samples==12,"quick returns for all crew "+seen);
            Debug.Log("FESTIVAL_COUNTER_POSE_OK heroes=4 settings=3");
        }

        int markedSteps;
        readonly Vector2[] stepAnchors=new Vector2[4];

        // Compare the visible section with the original quadratic at the
        // same point in time, including reversed and nearly vertical paths.
        void CheckTrailSlice()
        {
            var a=new Vector2(550,455);
            int checkedPoints=0;
            float worst=0,previous=0;
            foreach(var b in new[]{new Vector2(1410,250),new Vector2(150,640),
                new Vector2(550,650),a}) {
                foreach(float bow in new[]{-255f,-83,0,18,83,188}) {
                    Vector2 handle=(a+b)*.5f+Vector2.down*bow;
                    for(int i=0;i<=10;i++) for(int j=0;j<=10;j++) {
                        float travel=i*.1f,amount=j*.1f;
                        var path=new FlightTrail(a,b,bow,travel,amount);
                        for(int k=0;k<=8;k++) {
                            float u=k/8f;
                            float t=travel*(1-amount*(1-u));
                            var expected=Vector2.Lerp(Vector2.Lerp(a,handle,t),Vector2.Lerp(handle,b,t),t);
                            float error=Vector2.Distance(path.At(u),expected);
                            worst=Mathf.Max(error,worst);
                            checkedPoints++;
                            if(i==10 && j>0 && j<10 && k==4) {
                                var old=Vector2.Lerp(Vector2.Lerp(b,a,amount),b,u)+Vector2.down*(.5f*bow*Hop(u));
                                previous=Mathf.Max(previous,Vector2.Distance(old,expected));
                            }
                        }
                        if(j==0) CheckThat(path.Tip==path.Tail && path.Tip==path.Control,"trail fully recedes");
                        if(i>0 && j>0) {
                            var expected=Vector2.Lerp(handle-a,b-handle,travel).normalized;
                            if(expected.sqrMagnitude>.1f)
                                CheckThat(Vector2.Dot(expected,path.Heading)>.999f,"forward trail tangent");
                        }
                    }
                }
            }
            CheckThat(worst<.001f && previous>80,"trajectory error "+worst+" old="+previous);
            Debug.Log("FESTIVAL_TRAIL_OK points="+checkedPoints+" worst="+worst+" old="+previous);
        }

        void CheckRecordedAir(Impact hit,int cue)
        {
            var live=session;
            var clip=new Moment();
            clip.Append(live,hit);
            var recorded=clip.View(live.Players);
            int prior=lastSwing;
            CheckThat(screenView==null && film==null,"live ticket before clip");
            try {
                for(int i=0;i<2;i++) {
                    // A normal finish gets 54 ticks of recap. A saved solo
                    // highlight plays the same gesture in 46 ticks.
                    session=i==0?recorded:live;
                    film=i==0?null:clip;
                    screenView=i==0?null:recorded;
                    lastSwing=-1;
                    int voices=voice;
                    int before=cueCounts[cue];
                    void DrawAt(float fraction)
                    {
                        float time=recorded.Since+HitBeat.LiveFinish+
                            fraction*(Frame.ReplayTicks-HitBeat.LiveFinish);
                        var beat=new HitBeat(recorded,time);
                        CheckThat(beat.Recap && !beat.Landed,"replay windup");
                        ExchangeSound(beat,0);
                    }
                    DrawAt(.10f);
                    CheckThat(voice==voices,"silent at start of slow replay");
                    DrawAt(.14f);
                    CheckThat(voice==voices+i,"use actual clip duration");
                    DrawAt(.16f);
                    DrawAt(.16f);
                    DrawAt(.21f);
                    CheckThat(voice==voices+1 && cueCounts[cue]==before+1,
                        "one recorded gesture, even while paused "+hit.Verb+"/"+i);
                }
            } finally {
                session=live;
                film=null;
                screenView=null;
                lastSwing=prior;
            }
        }

        IEnumerator CheckTurnAir()
        {
            var end=new WaitForEndOfFrame();
            int prior=soloSpeed;
            nightMode=bossTrial=false;
            feedback=2; selected=0;
            for(int speed=0;speed<=2;speed++) {
                soloSpeed=speed;
                int seen=0;
                float rate=1+.5f*speed;
                int ready=0;
                for(int i=0;i<200;i++) {
                    float wind=i*.1f;
                    float pitch=SpringPitch(wind,rate);
                    if(pitch==0) continue;
                    float room=(wind-AirLead(rate))/(Frame.Rate*rate);
                    CheckThat(room>=tones[SpringCue].length/pitch,"click overlaps swing "+speed+"/"+i);
                    ready++;
                }
                CheckThat(ready>=Mathf.CeilToInt(10*Frame.Rate*rate/15),"spring at least two frames at 30 fps "+speed);
                int lead=Mathf.FloorToInt(AirLead(rate));
                for(uint seed=1;seed<=24 && seen!=65535;seed++) {
                    Practice(seed);
                    displayAt=Clock+90;
                    int guard=20000;
                    while(game.Phase!=Phase.Result && --guard>0 && seen!=65535) {
                        StepPractice(local);
                        if(!TurnFight || game.Between || game.Actor<0 || game.Streak!=0 ||
                            game.Verb<5 || game.Verb>8 || game.Cause==Technique.Overtime || game.Cause==Technique.Payback ||
                            game.TargetAt-game.PhaseTicks!=lead+1 || TurnPace.Rate(game,speed)!=rate) continue;
                        int hero=Weapon(game.Actor),verb=game.Verb;
                        int bit=1<<(hero*4+verb-5);
                        if((seen&bit)!=0) continue;
                        int cue=GestureIndex(hero,verb),before=cueCounts[cue],roll=game.Roll;
                        yield return end;
                        CheckThat(cueCounts[cue]==before,"premature attack sound "+hero+"/"+verb+"/"+speed);
                        StepPractice(local);
                        yield return end;
                        yield return end;
                        CheckThat(cueCounts[cue]==before+1 && roll==game.Roll,
                            "one windup per ticket "+hero+"/"+verb+"/"+speed+" delta="+(cueCounts[cue]-before));
                        for(int i=0;i<lead;i++) StepPractice(local);
                        yield return end;
                        var h=game.Latest;
                        CheckThat(cueCounts[cue]==before+1 && h!=null && h.At==game.Now && h.Root==roll &&
                            h.Verb==verb && h.From>=0 && Weapon(h.From)==hero,"air belongs to this attack "+roll);
                        if(speed==0) CheckRecordedAir(h,cue);
                        seen|=bit;
                    }
                }
                CheckThat(seen==65535,"air coverage "+speed+" mask="+seen);
            }
            soloSpeed=prior;
            Debug.Log("FESTIVAL_TURN_AIR_OK heroes=4 tickets=4 speeds=3 launches=48");
            Debug.Log("FESTIVAL_RECAP_AIR_OK gestures=16 finishes=16 highlights=16");
        }

        void CheckPropCues(bool loose)
        {
            using var mesh=new UnityEngine.UI.VertexHelper();
            var art=new DuoArt(mesh,new Rect(-80,-80,160,160),255);
            UIVertex v=default;
            int frames=0,peak=0;
            for(int hero=0;hero<4;hero++)
                for(int sign=-1;sign<=1;sign+=2)
                    for(int frame=0;frame<=24;frame++) {
                        mesh.Clear();
                        if(loose) art.LooseArt(hero,sign,frame/24f);
                        else art.ReadyArt(hero,sign,frame/24f);
                        peak=Mathf.Max(peak,mesh.currentVertCount);
                        CheckThat(mesh.currentIndexCount>0 && mesh.currentIndexCount%3==0,"prop triangles "+hero);
                        for(int j=0;j<mesh.currentVertCount;j++) {
                            mesh.PopulateUIVertex(ref v,j);
                            if(!(v.position.sqrMagnitude<80*80)) CheckThat(false,"prop cue bounds "+hero+" "+v.position);
                        }
                        frames++;
                    }
            CheckThat(peak<600,"compact prop mesh "+peak);
            string test=loose?"FESTIVAL_LOOSE_INK_OK":"FESTIVAL_READY_INK_OK";
            Debug.Log(test+" frames="+frames+" peak="+peak);
        }

        int ExpectedReady(int seat,int verb)
        {
            if(seat<0 || verb<5 || verb>8 || game.Turn.Kind==Surprise.Mask && game.Turn.Star==seat) return 0;
            return 1<<seat;
        }

        void CheckGestureInk()
        {
            using var mesh=new UnityEngine.UI.VertexHelper();
            var art=new DuoArt(mesh,new Rect(0,0,440,440),255,440,440);
            UIVertex vertex=default;
            int samples=0,peak=0;
            for(int hero=0;hero<4;hero++)
                for(int verb=5;verb<=8;verb++)
                    for(int dir=0;dir<8;dir++)
                        for(int frame=0;frame<=16;frame++)
                            for(int layer=0;layer<2;layer++) {
                                var u=new Vector2(Mathf.Cos(dir*Mathf.PI/4),Mathf.Sin(dir*Mathf.PI/4));
                                mesh.Clear();
                                bool front=layer==1;
                                art.ContactArt(hero,u,frame/17f,front,default,verb);
                                peak=Mathf.Max(peak,mesh.currentVertCount);
                                CheckThat(mesh.currentIndexCount>0 && mesh.currentIndexCount%3==0,"gesture triangles");
                                for(int j=0;j<mesh.currentVertCount;j++) {
                                    mesh.PopulateUIVertex(ref vertex,j);
                                    var p=vertex.position;
                                    if(!(front?p.sqrMagnitude<=79*79+.1f:Mathf.Abs(p.x)<=220 && Mathf.Abs(p.y)<=220))
                                        CheckThat(false,"gesture bounds "+hero+"/"+verb+" layer="+layer+" "+p);
                                }
                                samples++;
                            }
            CheckThat(samples==4352 && peak<=640,"compact gesture meshes "+peak);
            Debug.Log("FESTIVAL_GESTURE_INK_OK samples="+samples+" peak="+peak);
        }

        // Replay the same first hit with each ticket. Stamp the real
        // choice, never edit a stored hit, target, turn, or random state.
        IEnumerator CheckGestureContacts()
        {
            var end=new WaitForEndOfFrame();
            int prior=soloSpeed;
            soloSpeed=0;
            nightMode=bossTrial=false;
            shiftLevel=0;
            CheckGestureInk();
            var seeds=new uint[]{3,4,1,3,2,62,18,19};
            int seen=0,quiet=0,returned=0;
            for(int test=0;test<seeds.Length;test++) {
                int hero=test%4;
                bool self=test>=4;
                selected=hero;
                var first=(0,0,0,0,0,0,0);
                for(int verb=5;verb<=8;verb++) {
                    feedback=2;
                    Practice(seeds[test]);
                    displayAt=Clock+90;
                    int guard=500;
                    while(--guard>0) {
                        if(game.Picking) local.Stamp(game.Turn.Id,verb);
                        local.Tick();
                        var shot=game.Latest;
                        if(shot!=null && shot.From==hero && shot.Order==0) break;
                    }
                    var h=game.Latest;
                    CheckThat(guard>0 && h.From==hero && h.Verb==verb && h.Partner<0 && h.Cause==Technique.Basic &&
                        (self?h.To==hero:h.To<0) && h.Delta<0 && h.At==game.Now,"ordinary gesture "+hero+"/"+verb);
                    int cue=ImpactCue(new HitBeat(game,h.At+HitBeat.Flight)),before=cueCounts[cue];
                    int loops=cueCounts[LoopCue],errors=cueCounts[Mistake];
                    yield return end;
                    CheckThat(renderBeat.Hit==h && !renderBeat.Landed && visibleTurn.Receiver< -1 &&
                        loopHero<0 && cueCounts[cue]==before,"hidden before contact "+hero+"/"+verb);
                    StepPractice(local);
                    if(self) {
                        yield return end;
                        CheckThat(!renderBeat.Landed && visibleTurn.Receiver< -1 && loopHero==hero &&
                            Mathf.Abs(loopTravel-.5f)<.02f && cueCounts[cue]==before && cueCounts[LoopCue]==loops,
                            "outbound arc stays anonymous");
                        if(verb==5) Shot("rebound-air-"+hero);
                    }
                    StepPractice(local);
                    yield return end;
                    var observed=(h.At,h.To,h.Delta,game.Team,game.Enemy,game.Roll,game.Turn.Number);
                    if(verb==5) first=observed;
                    CheckThat(first==observed && game.Latest==h && renderBeat.Landed && renderBeat.Motion==0 &&
                        sparkSample.verb==verb && headlineShown==h && cueCounts[cue]==before+1,"one matching impact "+hero+"/"+verb);
                    CheckThat(self?loopHero==hero && loopTravel==1 && Vector2.Distance(loopPoint,sparkSample.origin)<20:loopHero<0,
                        "returning stroke on self-hit only "+hero+"/"+verb);
                    CheckThat(cueCounts[LoopCue]==loops+(self?1:0) && cueCounts[Mistake]==errors,
                        "one return sound instead of two alerts");
                    Shot((self?"rebound-":"gesture-")+hero+"-"+verb);
                    if(self) {
                        CheckStripLabel(hitText[3],"팀 "+(game.Team-h.Delta)+" → "+game.Team);
                        CheckThat(hitText[3].cachedTextGenerator.fontSizeUsedForBestFit>=19,
                            "readable team HP "+hero+"/"+verb);
                        returned++;
                    }
                    seen++;
                    for(int level=1;level>=0;level--) {
                        feedback=level;
                        yield return end;
                        CheckThat(headlineShown==h && game.Roll==first.Item6 && cueCounts[cue]==before+1 &&
                            cueCounts[LoopCue]==loops+(self?1:0) && cueCounts[Mistake]==errors &&
                            sparkSample.verb==(level==0?0:verb) && loopHero==(self && level>0?hero:-1),
                            "gesture respects feedback "+level);
                        if(hero==0 && verb==8) Shot((self?"rebound-quiet-":"gesture-quiet-")+level);
                        quiet++;
                    }
                }
            }
            soloSpeed=prior;
            feedback=2;
            Debug.Log("FESTIVAL_GESTURE_HITS_OK hits="+seen+" quiet="+quiet+" returns="+returned);
        }

        IEnumerator CheckTurnSteps()
        {
            var end=new WaitForEndOfFrame();
            CheckTrailSlice();
            CheckPropCues(false);
            CheckPropCues(true);
            yield return CheckTurnAir();
            int seen=0,settings=0,duos=0;
            nightMode=bossTrial=false;
            feedback=2; selected=0;
            for(uint seed=1;seed<=24 && (seen!=65535 || duos==0);seed++) {
                Practice(seed);
                displayAt=Clock+90;
                int guard=20000;
                while(game.Phase!=Phase.Result && --guard>0 && (seen!=65535 || duos==0)) {
                    StepPractice(local);
                    var h=game.Latest;
                    if(!InFight || h==null || h.From<0 || h.From==h.To || h.Order!=0 ||
                        h.At!=game.Now || h.Verb<5 || h.Verb>8 || h.Delta>=0 || h.Cause==Technique.Overtime) continue;
                    int seat=h.From,hero=game.Players[seat].Hero;
                    int verb=h.Verb-5,bit=1<<(4*hero+verb);
                    bool duet=h.Partner>=0 && h.Partner!=h.To && h.PartnerVerb>=5 && h.PartnerVerb<=8;
                    if((seen&bit)!=0 && (!duet || duos>0)) continue;
                    yield return end;
                    CheckThat(markedSteps==0 && !visibleTurn.Preparing,"no print at launch "+h.Verb);
                    int raised=ExpectedReady(seat,h.Verb)|ExpectedReady(h.Partner,h.PartnerVerb);
                    CheckThat(raisedProps==raised && visibleTurn.Receiver< -1,"ready actors only "+raisedProps+"/"+raised);
                    if(duet && duos==0) Shot("prime-duet");
                    StepPractice(local); StepPractice(local);
                    if(!InFight || game.Latest!=h) continue;
                    int time=game.Now,roll=game.Roll;
                    yield return end;
                    CheckThat(raisedProps==0,"no prop cue on contact");
                    int expected=(1<<seat)|(duet?1<<h.Partner:0);
                    CheckThat(markedSteps==expected,"turn step seats "+markedSteps+" expected "+expected+" "+h.Verb);
                    var anchor=stepAnchors[seat];
                    if(h.Verb==8) CheckThat(Mathf.Abs(anchor.y-cast[seat].Ground.y)<.1f,"slam on floor "+hero);
                    if(h.Verb==6) CheckThat(anchor.y<cast[seat].Ground.y-6,"jump shoe in air "+hero);
                    if((seen&bit)==0) Shot("stride-"+h.Verb+"-"+hero);
                    if(duet && duos++==0) Shot("stride-duet");
                    seen|=bit;
                    if((settings&(1<<verb))==0) {
                        feedback=1; yield return end;
                        CheckThat(markedSteps==expected,"reduced step "+verb);
                        feedback=0; yield return end;
                        CheckThat(markedSteps==0 && game.Now==time && game.Roll==roll,"no motion and no new draws "+verb);
                        feedback=2;
                        settings|=1<<verb;
                    }
                    for(int i=0;i<4 && InFight && game.Latest==h;i++) StepPractice(local);
                    if(InFight && game.Latest==h && h.Verb==8) {
                        yield return end;
                        Shot("stride-rest-"+hero);
                    }
                }
            }
            CheckThat(seen==65535 && settings==15 && duos>0,"coverage crew "+seen+" levels "+settings+" duos "+duos);
            Debug.Log("FESTIVAL_TURN_STEPS_OK heroes=4 tickets=4 levels=3 duos="+duos);
        }

        // Compare the two drawings at the same instant on either side of
        // the server posting a hit. Neither the target nor the outcome
        // should move a planted foot or flip the raised weapon in place.
        IEnumerator CheckHandoff()
        {
            var end=new WaitForEndOfFrame();
            int seen=0,verbs=0,heals=0,pairs=0,self=0,tests=0,flips=0,broken=0,closing=0;
            float farthest=0;
            float worstCord=0;
            int ropes=0;
            nightMode=bossTrial=false;
            selected=0;
            shiftLevel=0;
            var start=new Figure[4*3];
            for(uint seed=1;seed<=6;seed++) {
                Practice(seed);
                displayAt=Clock+90;
                int guard=20000;
                while(game.Phase!=Phase.Result && --guard>0) {
                    StepPractice(local);
                    if(!InFight || game.Turn.Step!=TurnStep.Acting || game.Actor<0 ||
                        game.Streak!=0 || game.Between || game.TargetAt-game.PhaseTicks!=1 ||
                        game.Verb<5 || game.Verb>8 || game.Cause==Technique.Overtime) continue;
                    int seat=game.Actor,hero=game.Players[seat].Hero,bit=1<<hero;
                    feedback=2;
                    if((seen&bit)==0 && game.Partner<0) {
                        yield return end;
                        CheckThat(raisedProps==ExpectedReady(seat,game.Verb),"raised prop on wind-up "+hero);
                        Shot("prime-"+hero);
                        feedback=1;
                        yield return end;
                        CheckThat(raisedProps==0,"quiet preparation");
                        feedback=0;
                        yield return end;
                        CheckThat(raisedProps==0,"still preparation");
                        feedback=2;
                        seen|=bit;
                    }
                    float at=game.Now+1;
                    var pending=new HitBeat(game,at);
                    for(int level=0;level<3;level++) {
                        feedback=level;
                        PoseExchange(pending,at,0,out _,out _,out _);
                        KeepInside();
                        System.Array.Copy(cast,0,start,4*level,game.Count);
                    }
                    StepPractice(local);
                    var h=game.Latest;
                    if(!InFight || h==null || h.At!=at || h.From!=seat || h.Order!=0) continue;
                    if(game.Turn.Step==TurnStep.Landing) closing++;
                    var beat=new HitBeat(game,at);
                    for(int level=0;level<3;level++) {
                        feedback=level;
                        PoseExchange(beat,at,game.Between?200:game.TargetAt-game.PhaseTicks,out _,out _,out _);
                        KeepInside();
                        if(level==2 && h.Partner>=0 && h.Cause==Technique.Duet) {
                            worstCord=Mathf.Max(worstCord,CheckReturningCord(cast[seat].Ground,cast[h.Partner].Ground));
                            ropes++;
                        }
                        for(int i=0;i<game.Count;i++) {
                            if(i!=seat && i!=h.Partner) continue;
                            var a=start[4*level+i];
                            var b=cast[i];
                            int who=game.Players[i].Hero;
                            float error=Vector2.Distance(WeaponPoint(a,who),WeaponPoint(b,who));
                            error=Mathf.Max(error,Vector2.Distance(a.Ground,b.Ground));
                            if(error>.01f || a.Pose!=4 || b.Pose!=4 ||
                                Mathf.Abs(a.Tilt-b.Tilt)>.01f || Mathf.Abs(a.Lift-b.Lift)>.01f) {
                                if(broken++<3) Debug.Log("FESTIVAL_MOVED hero="+who+" time="+at+" delta="+error+
                                    " ground="+a.Ground+"/"+b.Ground+" tilt="+a.Tilt+"/"+b.Tilt+" pose="+a.Pose+"/"+b.Pose);
                            }
                            if(a.Left!=b.Left) flips++;
                            farthest=Mathf.Max(farthest,error);
                            verbs|=1<<(4*hero+h.Verb-5);
                            if(h.Delta>=0) heals++;
                            if(h.To==i) self++;
                            if(i==h.Partner) pairs++;
                            tests++;
                        }
                    }
                }
            }
            CheckThat(seen==15 && verbs==65535 && tests>=300 && heals>0 && pairs>0 && self>0 &&
                closing>0 && flips==0 && broken==0,"prop handoff shifts="+broken+" flips="+flips+" largest="+farthest);
            CheckThat(ropes>0 && worstCord<.002f,"two arcs retrace prepared curve "+ropes+"/"+worstCord);
            Debug.Log("FESTIVAL_CORD_PATH_OK pairs="+ropes+" samples="+(ropes*170)+" error="+worstCord);
            Debug.Log("FESTIVAL_HANDOFF_OK levels=3 seen="+seen+" gestures="+verbs+" shots="+tests+" recovery="+heals+
                " supports="+pairs+" self="+self+" closing="+closing+" flipped="+flips+" shifted="+broken+" worst="+farthest);
        }

        IEnumerator CheckSpringStance()
        {
            var end=new WaitForEndOfFrame();
            int seen=0,partners=0,samples=0,quiet=0,springs=0;
            int prior=soloSpeed;
            selected=shiftLevel=soloSpeed=0;
            nightMode=bossTrial=false;
            feedback=2;
            for(uint seed=1;seed<=15 && (seen!=15 || partners==0 || springs==0);seed++) {
                Practice(seed);
                displayAt=Clock+90;
                int guard=15000;
                while(game.Phase!=Phase.Result && --guard>0 && (seen!=15 || partners==0 || springs==0)) {
                    StepPractice(local);
                    if(!InFight || !WindingSpring || game.Actor<0 || game.TargetAt-game.PhaseTicks!=12) continue;
                    int seat=game.Actor,hero=game.Players[seat].Hero,bit=1<<hero,mate=game.Partner;
                    if((seen&bit)!=0 && (mate<0?springs>0:partners>0)) continue;
                    yield return end;
                    CheckThat(plungerOwner!=null && cast[seat].Pose==PoseFrame.Brace &&
                        (mate<0 || cast[mate].Pose==PoseFrame.Brace),"crouch before firing "+hero);
                    if((seen&bit)==0) Shot("spring-"+hero);
                    if(mate>=0 && partners++==0) Shot("spring-duet");
                    seen|=bit;
                    for(int level=0;level<2;level++) {
                        feedback=level;
                        yield return end;
                        CheckThat(cast[seat].Pose==0 && cast[seat].Tilt==0 &&
                            plungerTime==.45f,"still before short swing "+hero+"/"+level);
                        quiet++;
                    }
                    feedback=2;
                    float x=cast[seat].Ground.x;
                    for(int t=0;t<=45;t++) {
                        float tick=game.Now+t/6f,wind=12-t/6f;
                        var beat=new HitBeat(game,tick);
                        PoseExchange(beat,tick,wind,out _,out _,out _);
                        var body=cast[seat];
                        var map=new PoseMap(body,hero);
                        var marks=Marks(hero,body.Drawing);
                        float shoe=Mathf.Max(map.Offset(marks.Back).y,map.Offset(marks.Front).y)-body.Lift;
                        CheckThat(Mathf.Abs(shoe)<2.2f && Mathf.Abs(body.Ground.x-x)<16,
                            "spring planted "+hero+"/"+t);
                        x=body.Ground.x;
                        samples++;
                    }
                    CheckThat(cast[seat].Pose==4,"spring hands off to swing");
                    int before=cueCounts[SpringCue];
                    StepPractice(local);
                    for(int level=0;level<2;level++) {
                        feedback=level;
                        yield return end;
                        CheckThat(cueCounts[SpringCue]==before,"quiet spring "+level);
                    }
                    feedback=2;
                    yield return end;
                    yield return end;
                    int expected=mate>=0?0:1;
                    CheckThat(cueCounts[SpringCue]==before+expected,"one spring for a long basic move only");
                    springs+=expected;
                }
            }
            soloSpeed=prior;
            CheckThat(seen==15 && partners>0 && springs>0,"spring cast "+seen);
            Debug.Log("FESTIVAL_SPRING_OK crew=4 pairs="+partners+" feet="+samples+" quiet="+quiet+" cues="+springs);
        }

        HitBeat renderBeat;
        RideMotion probeRide;
        Vector2 impactPush;

        // Compare a live accelerated frame against a normal hit sampled
        // at the same pose. The park still runs its own idle animation.
        void CheckParkImpact(float age)
        {
            float tick=renderBeat.Hit.At+HitBeat.Flight+age;
            var normal=new HitBeat(game,tick);
            var stage=new RideMotion(game,normal,probeRide.Contact,0,tick,2,0,rideTargets,0);
            CheckThat(probeRide.Contact!=Vector2.zero && probeRide.Flash>0 &&
                Mathf.Abs(probeRide.Pressure-stage.Pressure)<.003f &&
                Mathf.Abs(probeRide.Flash-stage.Flash)<.003f &&
                Mathf.Abs(probeRide.ImpactAge-stage.ImpactAge)<.001f &&
                Mathf.Abs(probeRide.Spring-stage.Spring)<.003f &&
                Mathf.Abs(probeRide.Loose-stage.Loose)<.003f,"park follows pose "+age);
            float across=Vector2.Dot(actorShift,Behind(impactPush));
            float want=(normal.Heavy?4:2)*normal.Power*normal.Shock*Hop(age/2);
            CheckThat(Mathf.Abs(across-want)<.005f,"camera follows pose "+age+" vs "+across);
        }

        // Sample actual draws either side of the normal freeze. Even if the
        // first frame lands a tick late at 2x, flash, headline and sound agree.
        IEnumerator CheckPacedContacts()
        {
            var end=new WaitForEndOfFrame();
            int prior=soloSpeed;
            bool wasFixed=fixedCamera;
            fixedCamera=false;
            selected=shiftLevel=0;
            nightMode=bossTrial=false;
            feedback=2;
            for(int speed=0;speed<=2;speed++) {
                soloSpeed=speed;
                float rate=1+.5f*speed;
                int seen=0;
                for(uint seed=1;seed<=24 && seen!=3;seed++) {
                    Practice(seed);
                    displayAt=Clock+90;
                    int guard=15000;
                    while(game.Phase!=Phase.Result && --guard>0 && seen!=3) {
                        StepPractice(local);
                        var h=game.Latest;
                        if(!InFight || h==null || h.At!=game.Now || h.From<0 || h.To>=0 || h.Partner>=0 ||
                            h.Delta>=0 || h.Order!=0 || TurnPace.Rate(game,speed)!=rate) continue;
                        var landing=new HitBeat(game,h.At+HitBeat.Flight);
                        int edge=landing.Heavy?2:1;
                        if((seen&edge)!=0) continue;
                        int cue=ImpactCue(landing),before=cueCounts[cue];
                        yield return end;
                        CheckThat(headlineShown!=h && visibleTurn.Receiver< -1 && cueCounts[cue]==before,
                            "no preview at pace "+speed);
                        CheckThat(probeRide.Impact==0 && probeRide.Flash==0 && actorShift==Vector2.zero,
                            "no early reaction at pace "+speed);
                        StepPractice(local); StepPractice(local);
                        if(!InFight || game.Latest!=h || TurnPace.Rate(game,speed)!=rate) continue;
                        int now=game.Now;
                        if(speed==2) StepPractice(local);
                        yield return end;
                        CheckThat(game.Latest==h && renderBeat.Hit==h && renderBeat.Landed && renderBeat.Motion==0 &&
                            headlineShown==h && cueCounts[cue]==before+1,"one landing "+speed+"/"+edge);
                        while(game.Now-now<edge) StepPractice(local);
                        yield return end;
                        int tint=landing.Heavy?0xff9571:0xffbc96;
                        CheckThat(Mathf.Abs(renderBeat.ContactAge-edge/rate)<.001f &&
                            (cast[BossSlot].Tint==tint)==(speed>0),"pose edge "+speed+"/"+edge+" age="+renderBeat.ContactAge);
                        CheckParkImpact(edge/rate);
                        Shot("pace-contact-"+speed+"-"+edge);
                        feedback=0;
                        yield return end;
                        CheckThat(renderBeat.ContactAge==edge && cast[BossSlot].Tint!=tint,"motion off at "+speed);
                        CheckThat(probeRide.Pressure==0 && probeRide.Impact==0 && actorShift==Vector2.zero,
                            "quiet park at "+speed);
                        feedback=2;
                        while(game.Now-now<RoomContact.CatchUp && game.Latest==h && InFight && !game.Picking)
                            StepPractice(local);
                        if(!InFight || game.Latest!=h || game.Picking) continue;
                        yield return end;
                        CheckThat(renderBeat.ContactAge==RoomContact.CatchUp && cueCounts[cue]==before+1,
                            "caught up before next strike "+speed+"/"+edge);
                        CheckParkImpact(RoomContact.CatchUp);
                        seen|=edge;
                    }
                }
                CheckThat(seen==3,"both hit weights at "+speed);
            }
            soloSpeed=prior;
            fixedCamera=wasFixed;
            Debug.Log("FESTIVAL_PACED_PARK_OK speeds=3 poses=6 quiet=6 catchup=6");
            Debug.Log("FESTIVAL_PACED_HITS_OK speeds=3 normal=3 heavy=3 quiet=6 catchup=6");
        }

        IEnumerator CheckCrewMotion()
        {
            CheckPoseMap();
            yield return CheckPacedContacts();
            yield return CheckSpringStance();
            yield return CheckHandoff();
            var end=new WaitForEndOfFrame();
            int seen=0;
            nightMode=bossTrial=false;
            selected=0; feedback=2; shiftLevel=0;
            for(uint seed=1;seed<14 && seen!=15;seed++) {
                Practice(seed);
                displayAt=Clock+90;
                int guard=20000;
                while(game.Phase!=Phase.Result && --guard>0 && seen!=15) {
                    StepPractice(local);
                    var h=game.Latest;
                    if(!InFight || h==null || h.Partner>=0 || h.From<0 || h.To==h.From ||
                        h.Delta>=0 || h.At!=game.Now || h.Cause==Technique.Overtime) continue;
                    int seat=h.From,hero=game.Players[seat].Hero;
                    if((seen&(1<<hero))!=0) continue;
                    int frames=0;
                    for(int age=0;age<=7;age++) {
                        if(age>0) StepPractice(local);
                        if(game.Latest!=h || !InFight) break;
                        if(age!=0 && age!=2 && age!=7) continue;
                        int before=game.Now;
                        yield return end;
                        var figure=cast[seat];
                        int expected=age==0?4:age==2?2:5;
                        CheckThat(game.Now==before && figure.Pose==expected,"brace, strike, recover "+hero+"/"+age+" got "+figure.Pose);
                        Vector2 tip=WeaponPoint(figure,hero);
                        CheckThat(tip.x>=0 && tip.x<1600 && tip.y>80 && tip.y<800,"onstage weapon "+hero+"/"+age);
                        if(age==2) CheckThat(figure.Left?tip.x<figure.Ground.x:tip.x>figure.Ground.x,"strike direction "+hero);
                        Shot("motion"+hero+"-"+age);
                        frames++;
                    }
                    if(frames==3) seen|=1<<hero;
                }
            }
            CheckThat(seen==15,"all crew reach follow-through "+seen);
            Debug.Log("FESTIVAL_CREW_MOTION_OK heroes=4 poses=12");
        }
    }
}
#endif
