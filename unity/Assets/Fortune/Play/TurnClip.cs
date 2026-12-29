#if FESTIVAL_PROBE
using System.Collections;
using UnityEngine;

namespace Sillyeok
{
    public sealed partial class FestivalGame
    {
        // Two ordinary duet mistakes, then one in-game replay for each
        // employee. Find moments by playing normally, without editing a roll.
        void FindCrewCuts(uint[] seeds,int[] times)
        {
            int found=0;
            for(uint seed=1;seed<=240 && found<6;seed++) {
                var p=new PracticeRound(seed,0,turns:true);
                var s=p.State;
                for(int guard=0;guard<16000 && s.Phase!=Phase.Result;guard++) {
                    StepPractice(p);
                    var h=s.Latest;
                    if(h==null || h.At!=s.Now || h.Order!=0 || h.To<0 || h.Delta>=0) continue;
                    int cut;
                    if(s.Phase==Phase.Replay && s.Team==0) {
                        var beat=new HitBeat(s,s.Now+HitBeat.LiveFinish+1);
                        if(!beat.Recap || beat.Index!=s.Hits.Count-1 || beat.Start!=beat.Index) continue;
                        cut=2+s.Players[h.To].Hero;
                    } else {
                        if(s.Phase!=Phase.Fight || h.Partner<0 || h.Cause!=Technique.Duet ||
                            !h.Blunder || s.Turn.Kind!=Surprise.Normal) continue;
                        cut=h.From==h.To || h.Partner==h.To?1:0;
                    }
                    if(seeds[cut]!=0) continue;
                    seeds[cut]=seed;
                    times[cut]=h.At;
                    if(++found==6) break;
                }
            }
            CheckThat(found==6,"recorded duets and falls "+found);
        }

        // Five three-second excerpts. The recorded frames run at half speed.
        // Keep only the effects already played by the match on the sound track.
        IEnumerator RecordEntries()
        {
            var end=new WaitForEndOfFrame();
            const int step=MovieFps*2/Frame.Rate,span=3*MovieFps,lead=11;
            var cuts=new (int zone,int series,int batch,int hit)[] {
                (12,0,0,7165), (11,0,0,8303), (12,0,0,7633), (2,2,0,1137), (11,2,2,7263)
            };
            int frames=span*cuts.Length,shifts=Notes.Shifts,frame=0,seen=0;
            BeginRecording(frames,out _,out _,music:false);
            recordingTurns=nightMode=true;
            network=bossTrial=automatic=false;
            soloSpeed=0;
            showHands=true;
            for(int cut=0;cut<cuts.Length;cut++) {
                var take=cuts[cut];
                int touch=take.hit+(int)HitBeat.Flight;
                BeginGaugeStage(take.zone,take.series,take.batch);
                feedback=2;
                turnJournal.Reset();
                var play=local;
                for(int f=0;f<span;f++,frame++) {
                    movieFrame=frame;
                    int target=touch-lead+f/step,guard=20000;
                    while(game.Now<target && game.Phase!=Phase.Result && --guard>0) StepPractice(play);
                    CheckThat(guard>0 && game.Now==target && Street && !menu && !turnGuide,
                        "street cut "+cut+" at "+f);
                    turnJournal.Observe(game);
                    displayAt=Clock-(f%step)/(float)(step*Frame.Rate);
                    yield return end;
                    if(f==lead*step) {
                        var n=Trip;
                        var h=renderBeat.Hit;
                        CheckThat(h!=null && h.At==take.hit && renderBeat.Landed &&
                            (cut==0?n.Goal==StreetGoal.Waves && n.Pack.Joined[2]==take.hit:
                            cut==1?n.Marks!=0 && (clearedUnits&n.Marks)!=0:
                            cut==2?n.Goal==StreetGoal.Rush && n.Pack.LastEntry==take.hit && h.Delta==-7:
                            cut==3?n.Goal==StreetGoal.Tail && n.Pack.Joined[5]==take.hit:
                            h.To==2 && h.Delta==2 && numberRect.width>0),"expected contact in cut "+cut);
                        Debug.Log("FESTIVAL_ENTRY_CUT id="+cut+" frame="+frame+" at="+h.At+
                            " zone="+n.Zone+" delta="+h.Delta+" from="+h.From+" to="+h.To);
                        seen++;
                    }
                    if(f==(lead+7)*step && (cut==2 || cut==3)) {
                        if(cut==2) CheckStripLabel(swapTitle,"1마리 난입");
                        else CheckStripLabel(swapStatus,"꼬리표 잡기");
                        CheckThat(headlineShown==renderBeat.Hit && renderBeat.Hit.At==take.hit,
                            "keep attacker on entry "+cut);
                    }
                    Shot("shot"+frame.ToString("D4"));
                }
            }
            movieFrame=-1;
            float peak=0;
            foreach(float value in mix) peak=Mathf.Max(peak,Mathf.Abs(value));
            CheckThat(frame==frames && seen==cuts.Length && peak>.02f && peak<1 && Notes.Shifts==shifts,
                "street capture coverage");
            SaveMix();
            Debug.Log("FESTIVAL_ENTRYCLIP_OK frames="+frames+" cuts="+seen+" peak="+peak.ToString("F4"));
        }

        // Play the two crowded landings through the next hand. Then show
        // the same two strikes live and in the journal, with no state edits.
        IEnumerator RecordFootwork()
        {
            var end=new WaitForEndOfFrame();
            const int frames=15*MovieFps,step=MovieFps*2/Frame.Rate;
            int shifts=Notes.Shifts,frame=0,contacts=0,hidden=0;
            float largest=0;
            Vector2 prior=default;
            BeginRecording(frames,out _,out _,music:false);
            recordingTurns=nightMode=showHands=true;
            network=bossTrial=automatic=false;
            soloSpeed=0;
            // Same seeds, tap order and unmodified powers as the gauge and
            // picture probes. The last case is run 5 of the 1952 route bag.
            var cuts=new (int zone,int start,int stop,int seconds)[] {
                (0,1290,1321,4),(11,8294,8315,3),(19,8503,8542,4)
            };
            Match match=null;
            for(int cut=0;cut<cuts.Length;cut++) {
                var take=cuts[cut];
                turnJournal.Reset();
                if(cut<2) BeginGaugeStage(take.zone,0,0);
                else {
                    selected=me=2;
                    shiftLevel=5;
                    local=null;
                    trialZone=-1;
                    match=Match.ForNight(3730023182u,new[]{0,1,2,3},new[]{2,5,13,19,23,26},31).WithTurns(true,5);
                    game=match.State;
                    Go(Page.Game);
                }
                feedback=2;
                for(int f=0;f<take.seconds*MovieFps;f++,frame++) {
                    movieFrame=frame;
                    int target=Mathf.Min(take.start+f/step,take.stop),guard=20000;
                    while(game.Now<target && game.Phase!=Phase.Result && --guard>0) {
                        if(cut<2) StepPractice(local);
                        else {
                            if(game.Picking) for(int i=0;i<4;i++)
                                CheckThat(match.Stamp(i,game.Turn.Id,5+i),"footwork input");
                            match.Tick();
                        }
                    }
                    CheckThat(guard>0 && game.Now==target && Street && Trip.Zone==take.zone,"footwork stage "+cut);
                    turnJournal.Observe(game);
                    displayAt=Clock-(game.Picking?0:(f%step)/(float)(step*Frame.Rate));
                    yield return end;
                    if(f%step==0 && (target==1301 || target==1311 || target==8305 || target==8512 || target==8532)) {
                        var h=renderBeat.Hit;
                        CheckThat(h!=null && h.At==target-HitBeat.Flight && renderBeat.Landed,"footwork contact "+target);
                        bool expected=target==1301?h.From==1 && Trip.Pack.Joined[2]==h.At:
                            target==1311?h.From==0 && h.To==3 && h.Delta==-2:
                            target==8305?h.From==0 && h.Partner==1 && h.Delta==-9:
                            target==8512?h.From==3 && h.To<0 && h.Delta==-7:
                            h.From==3 && h.To==0 && h.Delta==-3;
                        CheckThat(expected,"footwork roll "+target);
                        Debug.Log("FESTIVAL_FOOTWORK_HIT frame="+frame+" tick="+target+" from="+h.From+
                            " to="+h.To+" partner="+h.Partner+" change="+h.Delta);
                        contacts++;
                    }
                    if(cut==0) {
                        var feet=cast[1].Ground;
                        if(target>=1307 && !game.Picking) {
                            float stride=Vector2.Distance(prior,feet);
                            if(stride>largest) largest=stride;
                            bool stacked=GaugeBody(1).Contains(cast[BossSlot+2].Chest);
                            for(int i=0;i<game.Count;i++) if(i!=1 && GaugeBody(i).Contains(cast[1].Chest)) stacked=true;
                            if(stacked) hidden++;
                            if(stride>18 || stacked) Debug.Log("FESTIVAL_FOOTWORK_STEP frame="+frame+
                                " tick="+target+" feet="+feet+" distance="+stride+" hidden="+stacked);
                        }
                        prior=feet;
                    }
                    if(cut<2 && target==take.stop) CheckThat(game.Picking,"return to hand "+cut);
                    Shot("shot"+frame.ToString("D4"));
                }
            }

            // Finish the rest of this turn normally. Retain every intervening
            // hit, even the ones that fall out of the twelve-contact packet.
            for(int guard=0;!game.Picking && game.Phase==Phase.Fight && guard<600;guard++) {
                match.Tick();
                turnJournal.Observe(game);
            }
            CheckThat(game.Now==8731 && CanReview && turnJournal.Count==16 &&
                turnJournal[0].At==8510 && turnJournal[1].At==8530,"same completed turn");
            for(int index=0;index<2;index++) {
                movieFrame=frame;
                CheckThat(ReviewAction(index==0?"turnPhoto":"turnPhotoNext"),"open recorded strike");
                for(int f=0;f<2*MovieFps;f++,frame++) {
                    movieFrame=frame;
                    displayAt=Clock;
                    yield return end;
                    if(f==0) {
                        CheckThat(turnJournal.Selected==index && game.Now==8731,"review without moving time");
                        CheckPhotoLife(index);
                        CheckStripLabel(photoNet,"적  "+Plus(-6));
                        Debug.Log("FESTIVAL_FOOTWORK_PHOTO frame="+frame+" hit="+turnJournal[index].At+
                            " change="+turnJournal[index].Delta+" total=-6");
                    }
                    Shot("shot"+frame.ToString("D4"));
                }
            }
            movieFrame=-1;
            float peak=0;
            foreach(float value in mix) peak=Mathf.Max(peak,Mathf.Abs(value));
            CheckThat(frame==frames && contacts==5 && peak>.02f && peak<1 && Notes.Shifts==shifts,
                "footwork capture coverage");
            SaveMix();
            Debug.Log("FESTIVAL_FOOTWORK_OK frames="+frames+" hits="+contacts+" pictures=2 hidden="+hidden+
                " stride="+largest+" peak="+peak.ToString("F4"));
        }

        IEnumerator RecordCrewFalls()
        {
            var end=new WaitForEndOfFrame();
            const int step=MovieFps/Frame.Rate,frames=MovieFps*14;
            uint[] seeds=new uint[6];
            int[] times=new int[6];
            int paid=Notes.Shifts,frame=0,live=0,replayed=0;
            FindCrewCuts(seeds,times);
            BeginRecording(frames,out var melody,out var rhythm);
            recordingTurns=true;
            selected=me=soloSpeed=shiftLevel=0;
            local=null;
            automatic=network=bossTrial=nightMode=false;
            showHands=true;
            cueCounts=new int[tones.Length];
            int DuetCues() => cueCounts[Mistake]+cueCounts[MissLeadCue]+cueCounts[MissReplyCue];
            for(int cut=0;cut<6;cut++) {
                bool duet=cut<2;
                int at=times[cut],hero=cut-2;
                var practice=new PracticeRound(seeds[cut],me,turns:true);
                game=practice.State;
                Go(Page.Game);
                turnJournal.Reset();
                int first=duet?at-17:at+(int)HitBeat.LiveFinish+1;
                int length=duet?MovieFps*2:MovieFps*5/2;
                int earliest=-1,synced=-1,knots=0;
                int cue=duet?0:FirstShoe+hero;
                int before=-1;
                for(int f=0;f<length;f++,frame++) {
                    movieFrame=frame;
                    int target=first+f/step,guard=20000;
                    while(game.Now<target && --guard>0 && game.Phase!=Phase.Result) StepPractice(practice);
                    CheckThat(guard>0 && game.Now==target && !menu && !turnGuide,"clip clock "+cut+" "+f);
                    turnJournal.Observe(game);
                    float sub=(f%step)/(float)step;
                    displayAt=Clock-sub/Frame.Rate;
                    var beat=new HitBeat(game,target+sub);
                    var h=beat.Hit;
                    bool selectedHit=h!=null && h.At==at;
                    if(!duet) CheckThat(selectedHit && beat.Recap && h.To>=0 &&
                        game.Players[h.To].Hero==hero,"wrong landing replay "+cut);
                    if(selectedHit && before<0) before=duet?DuetCues():cueCounts[cue];
                    bool due=selectedHit && beat.Landed && (duet || beat.Thrown && beat.FloorAge>=0);
                    if(due && earliest<0) earliest=f;
                    yield return end;
                    if(selectedHit && duet && cordPair>=0) knots++;
                    if(selectedHit && synced<0) {
                        int got=(duet?DuetCues():cueCounts[cue])-before;
                        if(got>0) {
                            CheckThat(earliest>=0 && Mathf.Abs(earliest-f)<=1,"first audible frame "+cut+" "+earliest+"/"+f);
                            if(duet) {
                                CheckThat(knots>0 && cordPair<0 && got==(cut==0?2:1),"release and double take "+cut);
                                live++;
                            } else {
                                CheckThat(shownLanding==DuoArt.CrewFloor+hero && got==1,"same shoe and drawing "+hero);
                                replayed++;
                            }
                            synced=f;
                        }
                    }
                    Shot("shot"+frame.ToString("D4"));
                    WriteBed(melody,rhythm);
                }
                CheckThat(synced>=0 && (duet || cueCounts[cue]==before+1),"one matching sound per landing "+cut);
                Debug.Log("FESTIVAL_FALL_CUT id="+cut+" seed="+seeds[cut]+" at="+at+" frame="+(frame-length+synced));
            }
            movieFrame=-1; cueCounts=null;
            float peak=0;
            foreach(float sample in mix) peak=Mathf.Max(peak,Mathf.Abs(sample));
            CheckThat(frame==frames && live==2 && replayed==4 && Notes.Shifts==paid && peak>.02f && peak<1,
                "crew clip timing, levels and save");
            SaveMix();
            Debug.Log("FESTIVAL_FALLCLIP_OK frames="+frames+" duets="+live+" shoes="+replayed+" peak="+peak.ToString("F4"));
        }

        bool recordingTurns;

        // Four live contacts, slowed evenly to read the additional losses.
        // The sound mix runs at normal speed to preserve the punch spacing.
        IEnumerator RecordSplash()
        {
            var end=new WaitForEndOfFrame();
            const int step=MovieFps*2/Frame.Rate,take=MovieFps*3,frames=take*4,lead=18;
            var zones=new[]{1,8,16,16};
            var levels=new[]{0,0,NightBand.Late,NightBand.Overnight};
            var seats=new[]{1,2,0,0};
            var seeds=new uint[]{24,10,188,8};
            var hits=new[]{619,3687,10493,10435};
            var losses=new[]{3,3,7,4};
            int shifts=Notes.Shifts,frame=0,seen=0;
            recordingTurns=nightMode=true;
            bossTrial=automatic=false;
            soloSpeed=0;
            BeginRecording(frames,out var melody,out var rhythm);
            cueCounts=new int[tones.Length];
            for(int shot=0;shot<4;shot++) {
                int touch=hits[shot],start=touch-lead,extra=Mathf.Min(3,shot+1);
                trialZone=zones[shot]; shiftLevel=levels[shot]; selected=seats[shot];
                Practice(seeds[shot]);
                turnJournal.Reset();
                while(game.Now<start && game.Phase!=Phase.Result) {
                    if(game.Picking) local.Stamp(game.Turn.Id,5);
                    local.Tick();
                }
                CheckThat(game.Now==start && Street && !game.Picking,"splash reel start "+shot);
                int cue=FirstStubCue+extra-1,heard=cueCounts[cue];
                for(int i=0;i<take;i++) {
                    movieFrame=frame++;
                    while(game.Now<start+i/step && game.Phase!=Phase.Result) local.Tick();
                    turnJournal.Observe(game);
                    displayAt=Clock-(i%step)/(float)(step*Frame.Rate);
                    yield return end;
                    if(i<lead*step) CheckThat(splashStubs==0 && cueCounts[cue]==heard,"early secondary loss");
                    if(i==lead*step) {
                        var h=game.Latest;
                        var c=Trip.Pack.Trail[renderBeat.Index];
                        int main=c.MainChange(h.Delta);
                        CheckThat(h.At+HitBeat.Flight==touch && renderBeat.Landed && renderBeat.Motion==0 &&
                            splashStubs==c.Spill && splashFans==c.Spill && NightCatalog.Bits(c.Spill)==extra &&
                            main==-losses[shot] && h.Delta==main-extra && cueCounts[cue]==heard+1,
                            "visible splash and sound at "+movieFrame);
                        if(shot>=2) {
                            var b=Trip.Band;
                            CheckThat(b.Matches(h) && (shot==2?b.Power==10 && b.Change==3:
                                b.Unit==b.To && b.Before+main==1),"recorded guard "+shot);
                        }
                        seen++;
                        Debug.Log("FESTIVAL_SPLASHCLIP_HIT frame="+movieFrame+" main="+main+" extra="+extra+" total="+h.Delta);
                    }
                    Shot("shot"+movieFrame.ToString("D4"));
                    WriteBed(melody,rhythm);
                }
                CheckThat(cueCounts[cue]==heard+1,"one stub sound per contact");
            }
            movieFrame=-1;
            cueCounts=null;
            float peak=0;
            foreach(float value in mix) peak=Mathf.Max(peak,Mathf.Abs(value));
            CheckThat(frame==frames && seen==4 && peak>.02f && peak<1 && Notes.Shifts==shifts,"clean splash reel");
            SaveMix();
            Debug.Log("FESTIVAL_SPLASHCLIP_OK frames="+frame+" hits="+seen+" guards=2 peak="+peak.ToString("F4"));
        }

        // Use the first contact at tick 136 for both comparisons. Either
        // stamp four different actions in the same match, or hold the action
        // and find a naturally rolled strike on the foe, a friend and oneself.
        IEnumerator RecordGestures(bool compareTargets=false)
        {
            var end=new WaitForEndOfFrame();
            const int span=30,step=MovieFps/Frame.Rate,take=span*step;
            int takes=compareTargets?3:4,frames=take*4*takes;
            const int start=116,touch=136;
            int shifts=Notes.Shifts,frame=0,seen=0;
            var deals=compareTargets?new uint[]{28,16,644,11,12,1513,1,35,1032,3,127,860}:new uint[]{28,11,1,3};
            var friends=new int[]{3,0,1,0};
            shiftLevel=soloSpeed=0;
            recordingTurns=true;
            automatic=nightMode=bossTrial=false;
            BeginRecording(frames,out var melody,out var rhythm);
            cueCounts=new int[tones.Length];
            for(int hero=0;hero<4;hero++)
                for(int sample=0;sample<takes;sample++) {
                    selected=hero;
                    int verb=5+(compareTargets?hero:sample);
                    int goal=!compareTargets || sample==0?-1:sample==1?friends[hero]:hero;
                    Practice(deals[compareTargets?3*hero+sample:hero]);
                    turnJournal.Reset();
                    bool stamped=false;
                    int guard=300;
                    while(game.Now<start && guard-->0) {
                        if(game.Picking && !stamped) stamped=local.Stamp(game.Turn.Id,verb);
                        local.Tick();
                    }
                    CheckThat(stamped && game.Now==start && !game.Picking && game.Turn.Picks[hero]==verb,
                        "record real ticket "+hero+"/"+verb);
                    int mark=Smack+hero,heard=cueCounts[mark];
                    int errors=cueCounts[Mistake],returns=cueCounts[LoopCue];
                    for(int i=0;i<take;i++) {
                        movieFrame=frame++;
                        while(game.Now<start+i/step) local.Tick();
                        turnJournal.Observe(game);
                        displayAt=Clock-(i%step)/(float)(step*Frame.Rate);
                        yield return end;
                        if(i<(touch-start)*step)
                            CheckThat(visibleTurn.Receiver< -1 && cueCounts[mark]==heard &&
                                cueCounts[Mistake]==errors && cueCounts[LoopCue]==returns,"no early gesture "+frame);
                        if(i==(touch-start)*step) {
                            var h=game.Latest;
                            CheckThat(h!=null && h.From==hero && h.Verb==verb && h.To==goal && h.Delta==-4 &&
                                h.At+HitBeat.Flight==touch && renderBeat.Landed && renderBeat.Motion==0 &&
                                headlineShown==h && sparkSample.verb==verb && cueCounts[mark]==heard+1,
                                "gesture art, damage and sound on frame "+movieFrame);
                            seen++;
                            if(compareTargets) {
                                CheckThat((loopHero==hero)==(hero==goal) && game.Rule==0 &&
                                    game.Turn.Kind==Surprise.Normal,"same rules and self-hit path");
                                Debug.Log("FESTIVAL_RETURNCLIP_HIT frame="+movieFrame+" hero="+hero+
                                    " verb="+verb+" target="+goal+" change="+h.Delta);
                            } else Debug.Log("FESTIVAL_GESTURECLIP_HIT frame="+movieFrame+" hero="+hero+
                                " verb="+verb+" change="+h.Delta);
                        }
                        Shot("shot"+movieFrame.ToString("D4"));
                        WriteBed(melody,rhythm);
                    }
                    CheckThat(cueCounts[mark]==heard+1 && cueCounts[Mistake]==errors+(goal>=0 && goal!=hero?1:0) &&
                        cueCounts[LoopCue]==returns+(goal==hero?1:0) && game.Team==(goal<0?80:76) &&
                        game.Enemy==(goal<0?24:28) && game.Roll==(goal<0?2:1),"single hit on the recorded target");
                }
            movieFrame=-1;
            cueCounts=null;
            float peak=0;
            foreach(float value in mix) peak=Mathf.Max(peak,Mathf.Abs(value));
            CheckThat(frame==frames && seen==4*takes && peak>.02f && peak<1 && Notes.Shifts==shifts,"clean gesture reel");
            SaveMix();
            if(compareTargets) Debug.Log("FESTIVAL_RETURNCLIP_OK frames="+frame+" hits="+seen+" crew=4 enemy=4 ally=4 self=4 peak="+peak.ToString("F4"));
            else Debug.Log("FESTIVAL_GESTURECLIP_OK frames="+frame+" hits="+seen+" crew=4 verbs=4 hp=80/24 peak="+peak.ToString("F4"));
        }

        // Start each take at the natural final draw. The timeout seed
        // finishes its previous hit in this same window. No frame is patched.
        IEnumerator RecordRulings()
        {
            var end=new WaitForEndOfFrame();
            const int step=MovieFps/Frame.Rate,span=5*MovieFps,frames=span*3;
            uint[] seeds={3571,10300,177};
            int[] verdicts={BlackTicket.Finish,BlackTicket.Fired,Moment.Timeout};
            int shifts=Notes.Shifts,frame=0;
            selected=shiftLevel=soloSpeed=0;
            recordingTurns=true;
            automatic=nightMode=bossTrial=false;
            BeginRecording(frames,out var melody,out var rhythm);
            cueCounts=new int[tones.Length];
            for(int take=0;take<seeds.Length;take++) {
                Practice(seeds[take]);
                turnJournal.Reset();
                int guard=15000;
                while(--guard>0 && !(game.Phase==Phase.Fight && game.Cause==Technique.Overtime &&
                    game.Turn.Step==TurnStep.Acting)) {
                    if(game.Picking && !game.Turn.Chosen(me)) local.Stamp(game.Turn.Id,5);
                    local.Tick();
                }
                int start=game.Now,lead=game.TargetAt-game.PhaseTicks;
                int verdict=verdicts[take],cue=VerdictCue(verdict);
                CheckThat(guard>0 && game.Stage==2 && lead==32 && cueCounts[cue]==0,"natural deciding draw");
                for(int i=0;i<span;i++) {
                    movieFrame=frame++;
                    while(game.Now<start+i/step) local.Tick();
                    turnJournal.Observe(game);
                    displayAt=Clock-(i%step)/(float)MovieFps;
                    yield return end;
                    bool hit=i==34*step,again=i==58*step;
                    CheckThat(cueCounts[cue]==(i<34*step?0:i<58*step?1:2),"verdict beat "+movieFrame);
                    if(hit || again) {
                        CheckThat(Replay && game.Latest.At==start+lead && renderBeat.Hit==game.Latest &&
                            renderBeat.Landed && renderBeat.Recap==again && shownRuling==verdict &&
                            Moment.Verdict(game,game.Latest)==verdict,"verdict stamp "+movieFrame);
                        Debug.Log("FESTIVAL_RULINGCLIP_HIT frame="+movieFrame+" code="+verdict+
                            " delta="+game.Latest.Delta+" replay="+again);
                    }
                    Shot("shot"+movieFrame.ToString("D4"));
                    WriteBed(melody,rhythm);
                }
            }
            movieFrame=-1;
            cueCounts=null;
            float peak=0;
            foreach(float value in mix) peak=Mathf.Max(peak,Mathf.Abs(value));
            CheckThat(frame==frames && peak>.02f && peak<1 && Notes.Shifts==shifts,"unclipped verdict reel");
            SaveMix();
            Debug.Log("FESTIVAL_RULINGCLIP_OK frames="+frame+" verdicts=3 contacts=6 peak="+peak.ToString("F4"));
        }

        // Same 120 consecutive ticks from an unedited first match. Each
        // pass uses the real pace, renderer and mixer. Never speed up audio.
        IEnumerator RecordPace()
        {
            var end=new WaitForEndOfFrame();
            const int span=120,frames=360+240+180;
            int paid=Notes.Shifts,frame=0,total=0;
            selected=shiftLevel=0;
            recordingTurns=true;
            automatic=nightMode=false;
            BeginRecording(frames,out var melody,out var rhythm);
            cueCounts=new int[tones.Length];
            int[] ticks={17,49,67,82,97,107};
            for(int speed=0;speed<3;speed++) {
                soloSpeed=speed;
                Practice(14);
                for(int step=0;step<276;step++) StepPractice(local);
                turnJournal.Reset();
                int start=game.Now;
                int heard=0,held=0,duets=0,heavy=0,stubs=0,replies=0;
                CheckThat(start==258 && game.Stage==0,"pace start");
                // Sixth-ticks represent all three speeds exactly at 60 Hz.
                for(int t=0;t<span*6;t+=speed+2) {
                    movieFrame=frame++;
                    while(game.Now<start+t/6) StepPractice(local);
                    CheckThat(page==Page.Game && !turnGuide && !menu && !network && !game.Picking &&
                        TurnPace.Rate(game,speed)*2==speed+2,"ordinary turn at "+t);
                    turnJournal.Observe(game);
                    displayAt=Clock-(t%6)/(6f*Frame.Rate);
                    var beat=new HitBeat(game,game.Now+(t%6)/6f);
                    bool touch=heard<ticks.Length && t>=ticks[heard]*6;
                    int cue=touch?ImpactCue(beat):0,prior=cueCounts[cue];
                    yield return end;
                    // The previous hit stays visible through the new arc.
                    // The reacting player is in motion already. No new
                    // recipient, damage, charge or HP may appear yet.
                    bool reply=heard==2 || heard==5;
                    if(reply && !touch && t+speed+2>=ticks[heard]*6) {
                        var flying=renderBeat.Hit;
                        CheckThat(!renderBeat.Landed && visibleTurn.Receiver== -2 && headlineShown==null &&
                            renderBeat.Team==game.Team-HitBeat.TeamDelta(game,flying) &&
                            renderBeat.Enemy==game.Enemy-(flying.To<0?flying.Delta:0) &&
                            renderBeat.Charge==flying.ChargeBefore && visibleTurn.Owner==(heard==2?0:-1),
                            "no early reaction result at "+movieFrame);
                        CheckStripLabel(orderCaption,"시후 반격");
                        CheckOrder(game.Turn,visibleTurn.Owner);
                    }
                    if(touch) {
                        var h=beat.Hit;
                        CheckThat(h!=null && h.Delta<0 && h.At+HitBeat.Flight==start+ticks[heard] &&
                            renderBeat.Hit==h && renderBeat.Motion==0 && headlineShown==h &&
                            cueCounts[cue]==prior+1,"on-frame hit "+speed+"/"+heard);
                        if(h.Partner>=0) duets++;
                        if(renderBeat.Heavy) heavy++;
                        CheckThat(SimpleFight && visibleTurn.Owner>=-1,"visible order in the default view");
                        CheckOrder(game.Turn,visibleTurn.Owner);
                        if(reply) {
                            CheckThat(h.From==3 && visibleTurn.Owner==(heard==2?0:-1) && orderGesture==null,
                                "reaction in the original seat");
                            CheckStripLabel(orderCaption,"시후 반격");
                            replies++;
                        }
                        if(punchedNumber!=null) {
                            CheckThat(renderBeat.Heavy && punchedNumber==h && tornAt==0,"ticket on same contact");
                            stubs++;
                        }
                        Debug.Log("FESTIVAL_PACECLIP_HIT frame="+movieFrame+" pace="+speed+
                            " tick="+ticks[heard]+" by="+h.From+" to="+h.To+" change="+h.Delta);
                        heard++;
                    }
                    if(renderBeat.Landed && renderBeat.ContactAge<renderBeat.Freeze) held++;
                    Shot("shot"+movieFrame.ToString("D4"));
                    WriteBed(melody,rhythm);
                }
                Debug.Log("FESTIVAL_PACECLIP_PASS speed="+speed+" held="+held+" hits="+heard+
                    " heavy="+heavy+" pairs="+duets+" hp="+game.Team+"/"+game.Enemy);
                CheckThat(heard==6 && duets==1 && heavy>0 && held>=3*(heard-heavy)+5*heavy &&
                    held<=3*(heard-heavy)+6*heavy && game.Team==66 && game.Enemy==4,"matching pace pass "+speed);
                CheckThat(stubs>0 && stubs<=heavy,"at least one paper hit at each speed");
                CheckThat(replies==2,"a reaction on each side");
                Debug.Log("FESTIVAL_PACE_TICKETS_OK speed="+speed+" order="+heard+" stubs="+stubs+" replies="+replies);
                total+=heard;
            }
            movieFrame=-1;
            cueCounts=null;
            float peak=0;
            foreach(float value in mix) peak=Mathf.Max(peak,Mathf.Abs(value));
            CheckThat(frame==frames && peak>.02f && peak<1 && Notes.Shifts==paid,"three clean pace passes");
            SaveMix();
            Debug.Log("FESTIVAL_PACECLIP_OK frames="+frame+" speeds=3 hits="+total+" duet=3 hp=66/4 peak="+peak.ToString("F4"));
        }

        // Follow the last two turns of a real final. The roll, recovery,
        // return strike and the slow replay all belong to this run.
        IEnumerator RecordComeback()
        {
            var end=new WaitForEndOfFrame();
            const int frames=28*MovieFps,step=MovieFps/Frame.Rate;
            BeginRecording(frames,out var melody,out var rhythm);
            selected=shiftLevel=soloSpeed=0;
            recordingTurns=true;
            Practice(1912);
            for(int i=0;i<2856;i++) StepPractice(local);
            int start=Notes.Shifts;
            int hits=0,allies=0,wrong=0,slips=0;
            bool lastLife=false,counter=false;
            cueCounts=new int[tones.Length];
            for(movieFrame=0;movieFrame<frames;movieFrame++) {
                if(movieFrame>0 && movieFrame%step==0) StepPractice(local);
                turnJournal.Observe(game);
                displayAt=Clock-(movieFrame%step)/(float)MovieFps;
                var beat=new HitBeat(game,game.Now+(movieFrame%step)/(float)step);
                var h=beat.Hit;
                bool contact=h!=null && !beat.Recap && beat.Age==0;
                int before=cueCounts[SkidCue];
                int cue=contact?(h.Delta<0?ImpactCue(beat):h.To<0?WrongMedicine:CareCue):-1;
                int heard=cue>=0?cueCounts[cue]:0;
                yield return end;
                CheckThat(page==Page.Game && (InFight || Replay) && game.Stage==2 && !menu && !network && !turnGuide,
                    "live comeback");
                if(contact) {
                    hits++;
                    bool basic=h.Partner<0 && h.From>=0 && h.Cause==Technique.Basic;
                    if(basic && h.Delta>0) {
                        CheckThat(cueCounts[cue]==heard+1,"candy sound at touchdown");
                        if(h.To<0) wrong++; else allies++;
                    }
                    if(h.At==3203) lastLife=h.To==1 && h.Delta==-8 && game.Team==1 && game.Enemy==2;
                    if(beat.Finisher) {
                        CheckThat(cueCounts[cue]==heard+1,"counter impact synchronized");
                        counter=lastLife && h.From==1 && h.To<0 && h.Cause==0 && h.Order==1 && h.Delta==-2;
                    }
                    Debug.Log("FESTIVAL_COMEBACK_HIT frame="+movieFrame+" turn="+game.Turn.Number+
                        " by="+h.From+" to="+h.To+" change="+h.Delta+" hp="+game.Team+"/"+game.Enemy);
                }
                if(cueCounts[SkidCue]!=before) {
                    CheckThat(beat.Braking && skidAt==h.At && beat.Motion-beat.Footfall<.36f &&
                        cueCounts[SkidCue]==before+1,"heel sound and tread in the same frame");
                    slips++;
                    Debug.Log("FESTIVAL_COMEBACK_SHOE frame="+movieFrame+" to="+h.To);
                }
                Shot("shot"+movieFrame.ToString("D4"));
                WriteBed(melody,rhythm);
            }
            movieFrame=-1;
            cueCounts=null;
            float peak=0;
            foreach(float sample in mix) peak=Mathf.Max(peak,Mathf.Abs(sample));
            CheckThat(peak>.02f && peak<1 && slips>0 && counter && hits==21 && allies==1 && wrong==1 &&
                Replay && game.Team==1 && game.Enemy==0 && Notes.Shifts==start,
                "comeback coverage hits="+hits+" heals="+allies+"/"+wrong+" slips="+slips+" counter="+counter);
            SaveMix();
            Debug.Log("FESTIVAL_COMEBACK_OK frames="+frames+" hits="+hits+" candy="+allies+" wrong="+wrong+
                " hp=1 counter=1 skids="+slips+" peak="+peak.ToString("F4"));
        }

        // An uncut final from a real three-stage practice match. Start nine
        // ticks into the forecast and stop on the last frame of the replay.
        IEnumerator RecordCrew()
        {
            var end=new WaitForEndOfFrame();
            const int frames=39*MovieFps,step=MovieFps/Frame.Rate;
            selected=2; shiftLevel=soloSpeed=0;
            int paid=Notes.Shifts,hand=0,picks=0;
            automatic=false;
            recordingTurns=true;
            BeginRecording(frames,out var melody,out var rhythm);
            Practice(11533);
            for(int i=0;i<2316;i++) StepPractice(local);
            float until=Clock+15;
            yield return end;
            while(openingWins<0 && Clock<until) yield return end;
            CheckThat(openingWins>=0 && game.Stage==2 && game.Phase==Phase.Draw &&
                game.Team==14 && game.Enemy==48,"crew forecast");
            cueCounts=new int[tones.Length];
            int actors=0,seen=0,full=0,split=0,contacts=0,stubs=0;
            int returnCue=FirstNeutralCue+NeutralIndex(FloorSignal.Full);
            for(movieFrame=0;movieFrame<frames;movieFrame++) {
                if(movieFrame>0 && movieFrame%step==0) {
                    if(game.Picking) {
                        int card=game.Turn.Number%4;
                        // Keep the live hand open long enough to see the
                        // preview. These inputs select poses, never outcomes.
                        hand++;
                        if(hand>=5 && hand<=5+3*card && (hand-5)%3==0)
                            CheckThat(BrowseTickets(key=>key==KeyCode.RightArrow),"preview crew pose");
                        if(hand==29) {
                            CheckThat(BrowseTickets(key=>key==KeyCode.Return) &&
                                game.Turn.Picks[me]==card+5,"punch previewed crew ticket");
                            picks++;
                        }
                    } else hand=0;
                    local.Tick();
                }
                turnJournal.Observe(game);
                displayAt=Clock-(movieFrame%step)/(float)MovieFps;
                var beat=new HitBeat(game,game.Now+(movieFrame%step)/(float)step);
                bool touch=beat.Hit!=null && !beat.Recap && beat.Age==0;
                int before=cueCounts[returnCue],tears=cueCounts[SplitCue];
                if(game.Turn.Step==TurnStep.Showing && game.Turn.Stub==1) stubs=1;
                yield return end;
                if(touch) {
                    var h=beat.Hit;
                    contacts++;
                    if(h.Delta==0) {
                        CheckThat(heartHop>=0 && cueCounts[returnCue]==before+1,"capped heart at contact");
                        full++;
                    }
                    if(h.Double && beat.Damaging) {
                        CheckThat(splitTicket && cueCounts[SplitCue]==tears+1,"ticket and tear together");
                        split++;
                    }
                    if(beat.Heavy && !beat.Finisher && h.To>=0) actors|=1<<game.Players[h.To].Hero;
                    Debug.Log("FESTIVAL_CREWCLIP_HIT frame="+movieFrame+" turn="+game.Turn.Number+
                        " by="+h.From+" to="+h.To+" change="+h.Delta+" hp="+game.Team+"/"+game.Enemy);
                }
                if(looseHero>=0 && !beat.Recap && beat.Landed && beat.Damaging && beat.Hit.To>=0)
                    seen|=1<<looseHero;
                CheckThat(!network && page==Page.Game && game.Stage==2 && !menu &&
                    !turnGuide && game.Phase!=Phase.Result,"uncut crew final");
                Shot("shot"+movieFrame.ToString("D4"));
                WriteBed(melody,rhythm);
            }
            movieFrame=-1;
            cueCounts=null;
            float peak=0;
            foreach(float sample in mix) peak=Mathf.Max(peak,Mathf.Abs(sample));
            Debug.Log("FESTIVAL_CREWCLIP_STATS hits="+contacts+" mask="+actors+" ink="+seen+
                " hearts="+full+" doubles="+split+" jackpot="+stubs+" peak="+peak.ToString("F4"));
            CheckThat(picks==3 && contacts==26 && actors==15 && seen==15 && full==2 && split==1 && stubs==1 &&
                peak>.02f && peak<1 && Replay && game.Team==13 && game.Enemy==0 && Notes.Shifts==paid,
                "crew film coverage");
            SaveMix();
            Debug.Log("FESTIVAL_CREWCLIP_OK frames="+frames+" hits="+contacts+" picks="+picks+" employees=4 hearts="+full+
                " doubles="+split+" jackpot="+stubs+" hp="+game.Team+" peak="+peak.ToString("F4"));
        }


        // One uncut ticket-booth fight at normal speed. This is a real seed
        // with a gift, friendly fire and a fourth-turn black ticket at the brink.
        IEnumerator RecordTurns()
        {
            var end=new WaitForEndOfFrame();
            const int frames=43*MovieFps;
            BeginRecording(frames,out var melody,out var rhythm);
            selected=2; shiftLevel=0; soloSpeed=0;
            recordingTurns=true;
            if(!coaching) ToggleCoach();
            Practice(34616);
            yield return end;
            float until=Clock+15;
            while(openingWins<0 && Clock<until) yield return end;
            CheckThat(openingWins>=0 && game.Turn!=null && game.Now==0,"turn film forecast");
            int[] cards={0,3,1,2};
            int hand=0,shots=0,inputs=0,crew=0,gifts=0,duets=0,misfires=0;
            int rollFrames=0,punches=0,rollStart=-1;
            int[] punchAt={0,2,5,8,12,17};
            bool black=false,started=false;
            int step=MovieFps/Frame.Rate;
            cueCounts=new int[tones.Length];
            for(movieFrame=0;movieFrame<frames;movieFrame++) {
                if(movieFrame%step==0) {
                    if(game.Picking) {
                        hand++;
                        int card=cards[inputs%cards.Length];
                        if(hand==9) {
                            for(int j=0;j<=card;j++)
                                CheckThat(BrowseTickets(key=>key==KeyCode.RightArrow),"preview gesture");
                        }
                        if(hand==25) {
                            CheckThat(BrowseTickets(key=>key==KeyCode.Return) && game.Turn.Picks[me]==card+5,"submit gesture");
                            inputs++;
                        }
                    } else hand=0;
                    var prior=game.Latest;
                    if(FirstPreview && game.Age>=Reading.Settled) {
                        if(movieFrame/step+1==game.DrawTicks) {
                            Confirm("skip");
                            started=InFight;
                        }
                    } else local.Tick();
                    var h=game.Latest;
                    if(h!=null && h!=prior) {
                        shots++;
                        Debug.Log("FESTIVAL_FILM_HIT frame="+(movieFrame+step*2)+" turn="+game.Turn.Number+
                            " by="+h.From+" with="+h.Partner+" move="+h.Verb+" cause="+h.Cause+" to="+h.To+
                            " delta="+h.Delta+" hp="+game.Team+"/"+game.Enemy);
                        if(h.From>=0 && h.Delta<0) crew|=1<<h.From;
                        if(h.From>=0 && h.To<0 && h.Delta>0) gifts++;
                        if(h.From>=0 && h.To>=0 && h.Delta<0) misfires++;
                        if(h.Partner>=0) duets++;
                    }
                    if(game.Turn.Step==TurnStep.Showing && game.Turn.Kind==Surprise.Black) black=true;
                }
                displayAt=Clock-(movieFrame%step)/(float)MovieFps;
                yield return end;
                CheckThat(!menu && !turnGuide && !network && game.Stage==0,"uninterrupted first match");
                if(game.Turn.Step==TurnStep.Spinning) {
                    if(game.Turn.At!=rollStart) {
                        rollStart=game.Turn.At;
                        CheckThat(rollFrames%21==0,"start of roll");
                        Debug.Log("FESTIVAL_FILM_ROLL frame="+movieFrame+" turn="+game.Turn.Number);
                    }
                    int offset=rollFrames++%21;
                    if(punches<24 && offset==punchAt[punches%6]) punches++;
                    CheckThat(game.Turn.Stub==0 && drawnTicket==0 && printedHoles==1+(punches-1)%6 &&
                        cueCounts[SpinCue]==game.Turn.Number,"punches and sound frame "+movieFrame+
                        " at "+offset+" holes "+printedHoles+" hits "+punches+" cue "+cueCounts[SpinCue]);
                }
                Shot("shot"+movieFrame.ToString("D4"));
                WriteBed(melody,rhythm);
            }
            movieFrame=-1;
            CheckThat(started && inputs==4 && crew==15 && black && gifts==2 && duets==3 && misfires==5 &&
                game.Team==1 && game.Enemy==0 && Replay && !coaching,"full match to last hit");
            CheckThat(rollFrames==84 && punches==24 && cueCounts[SpinCue]==4,"four ticket rolls");
            Debug.Log("FESTIVAL_PRESS_CLIP_OK spins=4 frames="+rollFrames+" punches="+punches);
            int accents=0,motions=0;
            for(int i=FirstGestureCue;i<FirstSealCue;i++) {
                int n=cueCounts[i];
                accents+=n;
                if(n!=0) motions|=1<<((i-FirstGestureCue)/4);
            }
            cueCounts=null;
            float peak=0;
            int stereo=0;
            for(int i=0;i<mix.Length;i+=2) {
                peak=Mathf.Max(peak,Mathf.Max(Mathf.Abs(mix[i]),Mathf.Abs(mix[i+1])));
                if(Mathf.Abs(mix[i]-mix[i+1])>.005f) stereo++;
            }
            CheckThat(motions==7 && peak>.02f && peak<.89f && stereo>Hz,
                "turn motion mix "+motions+" peak="+peak+" stereo="+stereo);
            Debug.Log("FESTIVAL_TURN_MIX_OK motions=3 cues="+accents+" peak="+peak+" stereo="+stereo);
            SaveMix();
            Debug.Log("FESTIVAL_TURNCLIP_OK frames="+frames+" hands="+inputs+" crew=4 black=1 shots="+shots+
                " gifts="+gifts+" misfires="+misfires+" duets="+duets);
        }
    }
}
#endif
