#if FESTIVAL_PROBE
using System.Collections;
using UnityEngine;

namespace Sillyeok
{
    public sealed partial class FestivalGame
    {
        void CheckRollCall(bool result)
        {
            var labels=GetComponentsInChildren<UnityEngine.UI.Text>();
            int smallest=int.MaxValue;
            float bottom=244;
            for(int i=0;i<game.Count;i++) {
                string name=(me==i?(result?"나 · ":"나  /  "):"")+NameOf(i);
                bool found=false;
                foreach(var label in labels) {
                    if(!label.enabled || label.text!=name) continue;
                    var rect=label.rectTransform.anchoredPosition;
                    if(result && (label!=scoreNames[i] || rect.x<650 || rect.x>820)) continue;
                    var printed=label.cachedTextGenerator;
                    int size=printed.fontSizeUsedForBestFit;
                    CheckThat(printed.lineCount==1 && printed.characterCountVisible>=name.Length && size>=20,
                        "full nickname on one line "+i+" size="+size+" lines="+printed.lineCount);
                    smallest=Mathf.Min(smallest,size);
                    found=true;
                    break;
                }
                CheckThat(found,"full player name "+i);
                if(!result) continue;
                var row=options.Find(c=>c.Id=="slipWho"+(i+1));
                CheckThat(row!=null && row.Active,"missing receipt row "+(i+1)+" of "+game.Count+
                    " available="+RoundReceipt.Available(game)+" menu="+menu+" phase="+game.Phase+
                    " buttons="+options.Count);
                var area=row.Bounds;
                CheckThat(area.xMin<=593 && area.xMax>=1500 && area.yMin>=bottom && area.yMax<534,
                    "separate receipt for each face and arrow");
                bottom=area.yMax;
            }
            Debug.Log("FESTIVAL_FACES_OK count="+game.Count+" result="+result+" fontMin="+smallest);
            Shot((result?"votes-":"seals-")+game.Count);
        }

        // Stress the in-game camera with real draws and movements, and the
        // maximum frequency of four simultaneous six-letter speakers.
        IEnumerator CheckCrowd()
        {
            yield return CheckPassingReply();
            yield return CrowdSeries(true);
            yield return CrowdSeries(false);
        }

        // Sihoo apologises and gets hit just before everyone returns to
        // their rows. Bori passes in front of him as the tray slides in.
        IEnumerator CheckPassingReply()
        {
            var end=new WaitForEndOfFrame();
            int frames=0,jumps=0,blocked=0;
            float peak=0,shift=0;
            nightMode=showHands=true;
            network=false;
            PracticeRate=1;
            for(int pass=0;pass<4;pass++) {
                BeginGaugeStage(0,0,0);
                feedback=Mathf.Min(pass,2);
                ClearReactions();
                var play=local;
                local=null;
                int guard=1500;
                while(game.Now<1293 && game.Phase!=Phase.Result && --guard>0) StepPractice(play);
                var speaker=game.Players[3];
                CheckThat(guard>0 && speaker.Cheer==2 && speaker.CheerAt==1293,"apology in the prize street");
                int slices=pass==2?6:pass==1?3:1;
                int held=0;
                Vector2 last=default,relative=default;
                for(int n=0;n<Frame.CheerTicks;n++) {
                    if(pass!=3 || n%2==0) for(int part=0;part<slices;part++) {
                        carry=part/(float)(slices*Frame.Rate);
                        yield return end;
                        var bubble=balloons[3];
                        var plate=nameplates[3];
                        var centre=bubble.center;
                        Vector2 attached=centre-spots[3];
                        CheckThat(bubble.width>0 && speaker.CheerAt==1293 && game.Now==1293+n,
                            "same reply throughout the return");
                        bool Covers(Rect r) => r.width>0 && (bubble.Overlaps(r) || plate.Overlaps(r));
                        bool crowded=HitsTurnHud(plate,bubble) || Covers(numberRect) ||
                            Covers(contactPrint) || Covers(slashPrint);
                        for(int j=0;j<game.Count;j++) {
                            crowded|=Covers(crewSignals[j]) || Covers(PlayerBounds(j));
                            if(j!=3) crowded|=Covers(balloons[j]) || Covers(nameplates[j]);
                        }
                        if(bubble.Overlaps(plate)) crowded=true;
                        if(crowded) blocked++;
                        if(held++>0) {
                            float stride=Vector2.Distance(last,centre);
                            float slide=Vector2.Distance(relative,attached);
                            peak=Mathf.Max(peak,stride);
                            shift=Mathf.Max(shift,slide);
                            if(slide>160) jumps++;
                            if(stride>=130 || slide>160) {
                                Debug.Log("FESTIVAL_APOLOGY_MOVE pass="+pass+" tick="+game.Now+" part="+part+
                                    " previous="+last+" centre="+centre+" stride="+stride+" relative="+slide+
                                    " spot="+spots[3]+" name="+plate.center+" passer="+PlayerBounds(2));
                            }
                        }
                        if(pass==2 && (n==24 && part==3 || n==25 && part==0))
                            Shot("apology-"+n);
                        last=centre;
                        relative=attached;
                        frames++;
                    }
                    carry=0;
                    StepPractice(play);
                }
                yield return end;
                CheckThat(game.Picking && balloons[3].width==0,"apology ends at the hand");
            }
            PracticeRate=0;
            trialZone=-1;
            Debug.Log("FESTIVAL_APOLOGY frames="+frames+" blocked="+blocked+" jumps="+jumps+
                " peak="+peak+" relative="+shift);
            CheckThat(frames==294 && blocked==0 && jumps==0 && peak<155,"returning speaker "+peak);
        }

        bool HitsTurnHud(Rect tag,Rect bubble)
        {
            bool Touch(Rect r) => tag.Overlaps(r) || bubble.Overlaps(r);
            if(Touch(new Rect(0,game.Picking?586:728,1600,300)) ||
                TicketPanel && Touch(new Rect(0,0,1600,TicketBottom))) return true;
            if(headlineShown!=null && Touch(new Rect(350,88,834,62))) return true;
            if(!Street) return false;
            for(int j=0;j<roadSignCount;j++) if(Touch(roadSigns[j])) return true;
            for(int j=0;j<Trip.Units;j++)
                if(unitBars[j].width>0 && Touch(UnitGauge(j))) return true;
            return skyBounds.width>0 && Touch(skyBounds);
        }

        IEnumerator CrowdSeries(bool turns)
        {
            var end=new WaitForEndOfFrame();
            Application.targetFrameRate=120;
            var names=new[]{"파도랜드단골","대관람차조종","팝콘만열통째","사탕먹고도망"};
            int frames=0,visible=0,overTags=0,overTalk=0,overHit=0,outside=0,tagTag=0,tagHit=0;
            int flashes=0,cuts=0,coveredInk=0,marks=0,coveredMarks=0,rivals=0,coveredRivals=0;
            int shown=0,distant=0,compact=0,drums=0,covered=0;
            int picking=0,road=0,quick=0,cards=0,hidden=0;
            string prefix=turns?"turn-":"";
            int nearBody=0,talkBody=0,displaced=0,switched=0,priorStage=-1,farNames=0;
            var below=new bool[4];
            var speakers=new int[4];
            var positions=new Vector2[4];
            int flips=0,jumps=0,continued=0,withTag=0,swaps=0,screenJumps=0;
            double distance=0;
            var namesAt=new Vector2[4];
            var screenAt=new Vector2[4];
            float farDrum=0;
            float maxTail=0,maxOffset=0;
            float longest=0;
            TurnStep prevStep=TurnStep.None;
            int through=0,inMotion=0,crossings=0;
            float runnerStride=0;
            int[] groups={2,3,4,4,4,4,3,4,2};
            int sets=int.TryParse(Arg("crowds"),out int n)?Mathf.Clamp(n,1,24):1;
            for(int k=0;k<groups.Length*sets;k++) {
                priorStage=-1;
                int count=groups[k%groups.Length];
                var heroes=new int[count];
                for(int i=0;i<count;i++) heroes[i]=i;
                uint seed=9u+37u*(uint)k;
                nightMode=turns && k%groups.Length>=3;
                var match=nightMode?Match.ForNight(seed,heroes,new NightRoutes(seed).Next(),31):new Match(seed,heroes);
                if(turns) match.WithTurns(true,k%6);
                int steps=0;
                network=true;
                local=null;
                game=match.State;
                room=new Report {Playing=true,State=game,Seats=new Seat[count],Self=me=k%count};
                for(int i=0;i<count;i++) room.Seats[i]=new Seat {Hero=i,Name=names[i],Online=true};
                Go(Page.Game);
                ClearOdds();
                lastPhase=-1;
                coaching=false;
                feedback=k%3;
                while(game.Phase!=Phase.Result && (!turns || steps<840)) {
                    if(game.Picking && game.Turn.Waited>=5) for(int i=0;i<count;i++)
                        match.Stamp(i,game.Turn.Id,5+(i+game.Turn.Id)%4);
                    match.Tick();
                    steps++;
                    if(!turns && k<3 && game.Stage==0 && game.Phase==Phase.Draw && game.Age==32) {
                        yield return end;
                        CheckRollCall(false);
                    }
                    if(game.Phase!=Phase.Fight) continue;
                    for(int i=0;i<count;i++) {
                        if((game.Now+i*3)%8==0) match.Press(i,1+(i*3+game.Now/8)%(turns?4:8));
                        int voiceGroup=k<groups.Length?i:k%3==0?0:k%3==1?i%2:i;
                        match.React(i,1+(voiceGroup+game.Now/Frame.CheerTicks)%4);
                    }
                    // The match clock stands still while choosing. Inspect one
                    // waiting frame, then return to the moving four-tick sample.
                    if(game.Picking?game.Turn.Waited!=2:game.Now%4!=0) continue;
                    if(turns) {
                        if(game.Picking) picking++;
                        if(TicketPanel) cards++;
                        if(Street) road++;
                        if(!OnNight) quick++;
                    }
                    displayAt=Clock+60;
                    yield return end;
                    frames++;
                    int flags=0;
                    if(contactPrint.width>0) flashes++;
                    if(slashPrint.width>0) cuts++;
                    bool waiting=!turns && game.Cause==Technique.Payback && game.Latest!=null &&
                        game.Now-game.Latest.At>=4+HitBeat.Flight;
                    if(waiting) {
                        drums++;
                        farDrum=Mathf.Max(farDrum,Vector2.Distance(recordRect.center,Body(game.Actor).Chest));
                        if(recordRect.width<=0 || recordRect.Overlaps(numberRect) ||
                            recordRect.yMin<142 || recordRect.yMax>805 || recordRect.xMin<0 || recordRect.xMax>1600) {
                            covered++; flags|=64;
                        }
                    }
                    for(int i=0;i<count;i++) {
                        var box=balloons[i];
                        CheckThat(box.width>0 && box.height>0,"all speakers visible");
                        var tag=nameplates[i];
                        for(int j=0;j<(Street?Trip.Units:1);j++) {
                            var rival=RivalBounds(j);
                            if(rival.width<=0) continue;
                            if(i==0) rivals++;
                            if(tag.Overlaps(rival) || box.Overlaps(rival)) {
                                coveredRivals++;
                                flags|=2048;
                            }
                        }
                        if(turns && HitsTurnHud(tag,box)) { hidden++; flags|=512; }
                        float gap=Vector2.Distance(box.center,tag.center);
                        float dx=Mathf.Max(0,Mathf.Abs(box.center.x-tag.center.x)-(box.width+tag.width)*.5f);
                        float dy=Mathf.Max(0,Mathf.Abs(box.center.y-tag.center.y)-(box.height+tag.height)*.5f);
                        float tail=Mathf.Sqrt(dx*dx+dy*dy);
                        float offset=Mathf.Abs(spots[i].x-tag.center.x);
                        if(offset>90) displaced++;
                        if(offset>212 && ++farNames==1) Shot(prefix+"wide-name");
                        if(gap>242 || offset>212 && farNames<=4)
                            Debug.Log("FESTIVAL_CROWD_GAP frame="+frames+" speaker="+i+" player="+spots[i]+
                                " name="+tag+" speech="+box+" gap="+gap+" offset="+offset+
                                " rival="+RivalBounds(0)+" actor="+PlayerBounds(i)+" number="+numberRect+" flash="+contactPrint);
                        bool low=tag.center.y>spots[i].y-sizes[i]*.46f-lifts[i]*.5f;
                        if(priorStage==game.Stage && below[i]!=low) switched++;
                        if(priorStage==game.Stage && speakers[i]==game.Players[i].CheerAt) {
                            continued++;
                            if(below[i]!=low) flips++;
                            // Measure travel relative to the moving actor.
                            float travel=(positions[i]-(box.center-spots[i])).magnitude;
                            distance+=travel;
                            float screen=(screenAt[i]-box.center).sqrMagnitude;
                            if(screen>160*160) screenJumps++;
                            if(turns && prevStep==TurnStep.Acting && game.Turn.Step==TurnStep.Acting) {
                                inMotion++;
                                if(travel>160 && screen>400*400) crossings++;
                                // Sihoo runs across the wind-up soldier in the toy
                                // warehouse. Compare the last frames of one shout.
                                if(k==5 && i==3 && game.Now==376) {
                                    CheckThat(Street && !low && !below[i] && travel<160 && screen<160*160,
                                        "shout stays over the runner "+travel+" / "+Mathf.Sqrt(screen));
                                    runnerStride=Mathf.Sqrt(screen);
                                    through++;
                                }
                            }
                            if(travel>160) {
                                jumps++;
                                if((namesAt[i]-(tag.center-spots[i])).sqrMagnitude>120*120) withTag++;
                                if(below[i]!=low) swaps++;
                            }
                        }
                        namesAt[i]=tag.center-spots[i];
                        screenAt[i]=box.center;
                        below[i]=low;
                        speakers[i]=game.Players[i].CheerAt;
                        positions[i]=box.center-spots[i];
                        if(box.width<128) compact++;
                        if(tail>maxTail) {
                            if(maxTail<=45 && tail>45) Shot(prefix+"tail-"+frames);
                            maxTail=tail;
                        }
                        if(offset>maxOffset) {
                            if(maxOffset<=140 && offset>140) Shot(prefix+"offset-"+frames);
                            maxOffset=offset;
                        }
                        if(gap>longest) longest=gap;
                        if(gap>242) {
                            if(distant==0) Shot(prefix+"long-tail");
                            distant++;
                        }
                        visible++;
                        if(box.yMin<129 || box.yMax>808 || box.xMin<0 || box.xMax>1600) { outside++; flags|=8; }
                        if(box.Overlaps(numberRect)) { overHit++; flags|=4; }
                        if(waiting && (box.Overlaps(recordRect) || tag.Overlaps(recordRect))) {
                            covered++; flags|=64;
                        }
                        if(nameplates[i].Overlaps(numberRect)) { tagHit++; flags|=16; }
                        if(tag.Overlaps(contactPrint) || box.Overlaps(contactPrint) ||
                            tag.Overlaps(slashPrint) || box.Overlaps(slashPrint)) {
                            coveredInk++; flags|=1024;
                        }
                        for(int j=0;j<count;j++) {
                            if(turns && TurnFight && crewSignals[j].width>0) {
                                if(i==0) marks++;
                                if(tag.Overlaps(crewSignals[j]) || box.Overlaps(crewSignals[j])) {
                                    coveredMarks++;
                                    flags|=1024;
                                }
                            }
                            var body=PlayerBounds(j);
                            if(tag.Overlaps(body)) { nearBody++; flags|=128; }
                            if(box.Overlaps(body)) { talkBody++; flags|=256; }
                            if(box.Overlaps(nameplates[j])) { overTags++; flags|=1; }
                            if(j>=i) continue;
                            if(box.Overlaps(balloons[j])) { overTalk++; flags|=2; }
                            if(nameplates[i].Overlaps(nameplates[j])) { tagTag++; flags|=32; }
                        }
                    }
                    priorStage=game.Stage;
                    if(turns) prevStep=game.Turn.Step;
                    if(turns && frames==764 || (flags&~shown)!=0 || turns && TicketPanel && cards==1 ||
                        frames==1 || frames==125 || frames==126 || frames==193 || frames==237 ||
                        !turns && (frames==1898 || frames==7880 || frames==9513 || frames==9514) || frames==2082 || frames==258 || frames==286 || frames==553 || frames==711 || frames==765 || frames==12031 ||
                        frames==62233 || frames==63940) {
                        shown|=flags;
                        Debug.Log("FESTIVAL_CROWD_FRAME n="+frames+" flags="+flags+" players="+count+
                            " turns="+turns+" match="+k+" tick="+game.Now+" street="+Street+" step="+game.Turn?.Step);
                        Shot(prefix+"case-"+frames);
                    }
                }
                if(!turns && k<3) {
                    room.CanRegroup=true;
                    for(int i=0;i<count;i++) {
                        var seat=room.Seats[i];
                        seat.Online=i!=3;
                        seat.Lobby=seat.Online && i%2==0;
                        seat.Ready=seat.Online && !seat.Lobby;
                    }
                    yield return end;
                    CheckRollCall(true);
                    Select("slipWho"+(me+1));
                    yield return end;
                    CheckThat(receiptOpen && receiptSeat==me,"open highlighted player from the expanded row");
                    Select("closeSlip");
                    yield return end;
                }
                if((k+1)%groups.Length==0)
                    Debug.Log("FESTIVAL_CROWD_SET turns="+turns+" done="+((k+1)/groups.Length)+" frames="+frames+
                        " bubbles="+visible+" collisions="+(overTags+overTalk+overHit+outside+tagTag+tagHit+coveredInk+nearBody+talkBody+hidden+covered)+
                        " flips="+flips+" jumps="+jumps+
                        " distant="+distant+" centerGap="+longest.ToString("F1"));
            }
            string stats="frames="+frames+" bubbles="+visible+" pick="+picking+" road="+road+" quick="+quick+" tickets="+cards+" hud="+hidden+" vsNames="+overTags+" vsSpeech="+overTalk+
                " vsNumbers="+overHit+" bounds="+outside+" nameName="+tagTag+" nameNumber="+tagHit+
                " flashes="+flashes+" cuts="+cuts+" coveredInk="+coveredInk+
                " drums="+drums+" covered="+covered+" farDrum="+farDrum.ToString("F1")+
                " far="+distant+" centerGap="+longest.ToString("F1")+" compact="+compact+
                " tail="+maxTail.ToString("F1")+" offset="+maxOffset.ToString("F1")+
                " continuous="+continued+" flips="+flips+" jumps="+jumps+
                " displaced="+displaced+" wide="+farNames+" switched="+switched+" tagBody="+nearBody+" speechBody="+talkBody;
            CheckThat(frames>0 && visible>2*frames,"varied exercise");
            Debug.Log("FESTIVAL_MOVING_SPEECH turns="+turns+" avg="+(distance/Mathf.Max(1,continued)).ToString("F2")+
                " big="+jumps+" withTag="+withTag+" swaps="+swaps+" screen="+screenJumps);
            if(turns) {
                CheckThat(picking>0 && road>0 && quick>0,"turn coverage "+stats);
                CheckThat(through==1 && inMotion>0,"moving speaker across a rival");
                Debug.Log("FESTIVAL_RUNNING_SPEECH_OK side="+through+" stride="+runnerStride+
                    " pairs="+inMotion+" crossings="+crossings);
                CheckThat(marks>0 && coveredMarks==0,"crew marks "+marks+" covered="+coveredMarks);
                Debug.Log("FESTIVAL_CREW_MARKS_OK count="+marks+" covered="+coveredMarks);
            }
            CheckThat(rivals>0 && coveredRivals==0,"rival labels "+rivals+" covered="+coveredRivals);
            Debug.Log("FESTIVAL_RIVAL_LABELS_OK turns="+turns+" count="+rivals+" covered="+coveredRivals);
            CheckThat(coveredInk+hidden+overTags+overTalk+overHit+outside+tagTag+tagHit+distant+covered+nearBody+talkBody==0,stats);
            Debug.Log((turns?"FESTIVAL_TURN_CROWD_OK ":"FESTIVAL_CROWD_OK ")+stats);
        }
    }
}
#endif
