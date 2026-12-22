#if FESTIVAL_PROBE
using System;
using System.Collections;
using System.Globalization;
using UnityEngine;
using UnityEngine.Profiling;

namespace Sillyeok
{
    public sealed partial class FestivalGame
    {
        // Keep the offline player at real speed. Exercise the production
        // input paths against a second match with nobody pressing anything.
        sealed class RunStats
        {
            public int Runs,Wins,Inputs,Contacts,Endings,MaxAudioGap,Portraits;
            public int ReviewedTurns,ManualTurns,AutomaticTurns,DuetHits,StoppedRuns,Rematches;
            int frames,longFrames;
            readonly int[] ms=new int[1001];
            readonly double start=Time.realtimeSinceStartupAsDouble;
            public double Elapsed => Time.realtimeSinceStartupAsDouble-start;

            public void FrameSample()
            {
                float time=Time.unscaledDeltaTime*1000;
                frames++;
                ms[Mathf.Clamp(Mathf.CeilToInt(time),0,1000)]++;
                if(time>50) longFrames++;
            }

            public void Log(string tag)
            {
                int i=0,total=0;
                while(i<ms.Length-1 && total+ms[i]<frames*.95) total+=ms[i++];
                Debug.Log(string.Format(CultureInfo.InvariantCulture,
                    "FESTIVAL_MARATHON{0} seconds={1:F1} games={2} wins={3} contacts={4} inputs={5} frames={6} p95UpperMs={7} over50={8} heapMiB={9:F2} unityMiB={10:F2} endings={11} audioGapSamples={12} photos={13}",
                    tag,Elapsed,Runs,Wins,Contacts,Inputs,frames,i,longFrames,
                    GC.GetTotalMemory(false)/1048576d,Profiler.GetTotalAllocatedMemoryLong()/1048576d,Endings,MaxAudioGap,Portraits));
            }
        }

        static bool SameContact(Impact a,Impact b) =>
            a==null?b==null:b!=null && a.Root==b.Root && a.Order==b.Order && a.At==b.At &&
            a.From==b.From && a.To==b.To && a.Delta==b.Delta && a.Cause==b.Cause &&
            a.Cue==b.Cue && a.Partner==b.Partner && a.Double==b.Double && a.ChargeBefore==b.ChargeBefore;

        // A part at zero gain still advances. The mixer can roll over between
        // two reads, so use circular distance and report the largest observed gap.
        void InspectScoreClock(RunStats stats)
        {
            int length=tune.clip.samples;
            CheckThat(length==ScoreLength && tune.isPlaying,"park music stopped");
            int position=tune.timeSamples;
            for(int i=-1;i<parts.Length;i++) {
                var part=i<0?beat:parts[i];
                CheckThat(part.isPlaying && part.clip.samples==length,"stage stem stopped");
                int d=Math.Abs(position-part.timeSamples);
                stats.MaxAudioGap=Math.Max(stats.MaxAudioGap,Math.Min(d,length-d));
            }
        }

        // Run the normal solo loop, alternating manual stamps and F3. A
        // second practice round makes other choices and never opens a menu.
        // Its dice, HP, target and winning moment must remain identical.
        bool marathonTurns;
        uint turnRunSeed;
        static uint TournamentSeed(int run) => unchecked(0x31415927u+(uint)run*2654435761u);

        void CompareTurnRun(PracticeRound reference)
        {
            var other=reference.State;
            int ticks=0;
            // Entering the spinner clears the previous receipts without
            // advancing Now. The last person may take as long as they need.
            while(other.Now<game.Now || other.Picking && !game.Picking && other.Now==game.Now) {
                if(++ticks>1000) { CheckThat(false,"reference catch-up"); return; }
                if(other.Picking && !other.Turn.Chosen(me)) {
                    // By the time the real clock moves we know the actual
                    // stamp. Always use a different one in the comparison.
                    int choice=game.Turn.Picks[me];
                    CheckThat(other.Turn.Id==game.Turn.Id && choice>=5 && choice<=8,"actual stamp before clock advances");
                    int pick=choice==8?5:choice+1;
                    CheckThat(reference.Stamp(other.Turn.Id,pick),"independent stamp");
                }
                reference.Tick();
            }
            CheckThat(other.Now==game.Now && other.Team==game.Team && other.Enemy==game.Enemy &&
                other.Phase==game.Phase && other.Stage==game.Stage && other.Rule==game.Rule &&
                other.Turn.Id==game.Turn.Id && other.Turn.Step==game.Turn.Step &&
                other.Turn.Stub==game.Turn.Stub && other.Charge==game.Charge &&
                other.Roll==game.Roll && SameContact(other.Latest,game.Latest),"turn reference disagrees");
        }

        IEnumerator WatchTurnTournament(RunStats stats)
        {
            var end=new WaitForEndOfFrame();
            var reference=new PracticeRound(turnRunSeed,me,turns:true,level:shiftLevel);
            int turns=0,handled=-1,studied=-1,at=-1;
            bool paused=false;
            double started=stats.Elapsed;
            Debug.Log("FESTIVAL_TURN_RUN_START game="+(stats.Runs+1)+" seed="+turnRunSeed+
                " seat="+me+" speed="+soloSpeed+" effects="+feedback);
            while(true) {
                yield return end;
                stats.FrameSample();
                CheckThat(stats.Elapsed-started<420 && !network && page==Page.Game && game.Turn!=null,"turn tournament stalled");
                CompareTurnRun(reference);
                var h=game.Latest;
                if(h!=null && h.At!=at) {
                    stats.Contacts++;
                    if(h.Partner>=0) stats.DuetHits++;
                    at=h.At;
                }
                if(game.Phase==Phase.Result) break;
                if(CanRead && game.Stage!=studied && game.Age>=Reading.Settled) {
                    studied=game.Stage;
                    int frozen=game.Now;
                    Select("readMore");
                    for(int f=0;f<8;f++) yield return end;
                    CheckThat((studyOdds || FirstPreview && allFirstStamps) && game.Now==frozen,"reading the opening");
                    if(FirstPreview || (stats.Runs+studied)%2==0) Select("skip");
                    else Select("readMore");
                    continue;
                }
                if(!InFight) continue;
                if(!paused && !game.Between && game.Age>=50) {
                    int frozen=game.Now;
                    Toggle();
                    for(int f=0;f<17;f++) yield return end;
                    CheckThat(menu && game.Now==frozen,"turn menu holds time");
                    Toggle();
                    paused=true;
                    stats.StoppedRuns++;
                    continue;
                }
                var t=game.Turn;
                if(!game.Picking || handled==t.Id) continue;
                handled=t.Id; turns++;
                CheckThat(!t.Chosen(me) && !turnJournal.Pinned && !turnGuide,"fresh choice");
                if(turns==1) {
                    Select("turnGuide");
                    float until=Clock+.51f;
                    while(Clock<until) yield return end;
                    CheckThat(turnGuide && game.Picking && !t.Chosen(me),"F2 keeps a fresh choice");
                    Select("turnGuide"); yield return end;
                }
                bool autoPick=turns%2==0;
                if(automatic!=autoPick) { Select("turnAuto"); yield return end; }
                if(t.Number>1 && autoPick && turnJournal.Known>0) {
                    int frozen=game.Now;
                    CheckThat(turnJournal.Ready(game),"previous turn ready");
                    Select("turnRecap"); yield return end;
                    Select("turnPhoto"); yield return end;
                    CheckThat(PinnedReview && turnJournal.Selected>=0,"turn photo opens");
                    CheckPhotoLife(turnJournal.Selected);
                    int last=turnJournal.Selected;
                    if(turnJournal.Known>1) {
                        Select("turnPhotoNext"); yield return end;
                        CheckThat(last!=turnJournal.Selected,"advance one hit");
                        CheckPhotoLife(turnJournal.Selected);
                    }
                    float until=Clock+.54f;
                    while(Clock<until) yield return end;
                    CheckThat(PinnedReview && game.Picking && !t.Chosen(me) && frozen==game.Now,
                        "no automatic choice during review");
                    Select("turnPhotoClose"); yield return end;
                    CheckThat(!PinnedReview && !t.Chosen(me),"closing photo preserves input window");
                    stats.ReviewedTurns++;
                }
                if(autoPick) {
                    float until=Clock+2;
                    while(game.Picking && !t.Chosen(me) && Clock<until) yield return end;
                    CheckThat(t.Picks[me]==5+((handled+me)%4),"automatic choice after reading");
                    stats.AutomaticTurns++;
                } else {
                    int card=(stats.Runs+turns/2)%4;
                    Select(TurnButtons[card]);
                    CheckThat(t.Picks[me]==5+card && !StampTurn(5+(card+1)%4),"one manual stamp");
                    stats.ManualTurns++;
                }
            }
            CheckThat(turns>0 && game.Players[me].Inputs==turns && game.Turn.Draws==turns,"one input per completed draw");
            Debug.Log("FESTIVAL_TURN_RUN_FINISH game="+(stats.Runs+1)+" turns="+turns+
                " seconds="+(stats.Elapsed-started).ToString("0.00",CultureInfo.InvariantCulture));
            yield return CheckTournamentResult(reference.State,stats);
        }


        IEnumerator WatchTournament(uint seed,RunStats stats)
        {
            var end=new WaitForEndOfFrame();
            selected=stats.Runs%4;
            var idle=new Match(seed,0,1,2,3);
            Practice(seed);
            keys.Reset((stats.Runs&1)==1);
            keys.ToggleHistory=(stats.Runs&2)!=0;
            ControlHints();
            KeyCode tap=KeyCode.None,walk=KeyCode.None,cheer=KeyCode.None;
            bool record=false,lastRecord=false;
            Func<KeyCode,bool> down=k=>k==tap || k==cheer || (k==keys[FightKeys.History] && record!=lastRecord);
            Func<KeyCode,bool> held=k=>k==walk || (k==keys[FightKeys.History] && record);
            int studied=-1;
            int input=0,nextPress=0,nextCall=0,at=-1;
            bool paused=false;
            double started=stats.Elapsed;
            while(true) {
                yield return end;
                stats.FrameSample();
                CheckThat(stats.Elapsed-started<420 && !network && page==Page.Game,"marathon tournament stalled");
                var control=idle.State;
                while(control.Now<game.Now && control.Phase!=Phase.Result) idle.Tick();
                CheckThat(control.Now==game.Now && control.Team==game.Team && control.Enemy==game.Enemy &&
                    control.Phase==game.Phase && control.Stage==game.Stage && control.Rule==game.Rule &&
                    control.Charge==game.Charge && control.Roll==game.Roll && SameContact(control.Latest,game.Latest),
                    "appearance or player input changed a draw");
                if(game.Latest!=null && game.Latest.At!=at) { at=game.Latest.At; stats.Contacts++; }
                inspecting=false;
                if(game.Phase==Phase.Result) break;
                if(!InFight) {
                    record=lastRecord=false;
                    if(CanRead && game.Stage!=studied && game.Age>=Reading.Settled) {
                        studied=game.Stage;
                        int frozen=game.Now;
                        Select("readMore");
                        for(int f=0;f<9;f++) yield return end;
                        CheckThat(studyOdds && game.Now==frozen,"reading clock");
                        Select((stats.Runs+studied)%3==1?"skip":"readMore");
                    }
                    continue;
                }
                if(!paused && game.Age>=50) {
                    int stopped=game.Now;
                    Toggle(true);
                    for(int f=0;f<23;f++) yield return end;
                    CheckThat(menu && game.Now==stopped && buffered==0,"solo pause holds the clock");
                    Toggle();
                    paused=true;
                }
                tap=cheer=KeyCode.None;
                if(game.Now>=nextPress) {
                    int slot=4+input++%4;
                    tap=keys[slot==4 && (input&4)!=0?FightKeys.ExtraAttack:slot];
                    nextPress=game.Now+6;
                }
                walk=keys[(input+stats.Runs)%4];
                if(game.Now>=nextCall) {
                    cheer=keys[FightKeys.Cheer+(input+game.Stage)%4];
                    nextCall=game.Now+83;
                }
                record=game.Age%207>=173;
                ReadFightControls(down,held);
                CheckThat(ShowingHistory==record,"mapped history control");
                inspecting=record;
                lastRecord=record;
            }
            CheckThat(paused && game.Players[me].Inputs>0,"manual input and pause");
            yield return CheckTournamentResult(idle.State,stats);
        }

        IEnumerator CheckTournamentResult(Frame expected,RunStats stats)
        {
            var end=new WaitForEndOfFrame();
            CheckThat(game.Won==expected.Won &&
                game.Prize==expected.Prize && game.Star==expected.Star &&
                game.Moments.Count==game.Stage+1,"end of comparison match");
            for(int i=0;i<Bingo.Count;i++) CheckThat(game.Bingo[i].Equals(expected.Bingo[i]),"bingo changed with input");
            for(int i=0;i<=game.Stage;i++) {
                var a=game.Moments[i].Hits;
                var b=expected.Moments[i].Hits;
                CheckThat(a.Count==b.Count && roundForecasts[i]!=null && titleForecasts[i]!=null,"results and forecasts");
                for(int j=0;j<a.Count;j++) CheckThat(SameContact(a[j],b[j]),"highlight changed with input");
            }
            var baseline=Wire.Encode(game);
            CheckThat(RoundReceipt.Available(game) && RoundReceipt.Valid(game),"complete receipt");
            for(int j=0;j<game.Receipts.Length;j++)
                CheckThat(Wire.Encode(game.Receipts[j])==Wire.Encode(expected.Receipts[j]),"receipt changed with input");
            var stickers=collected;
            Select("ending");
            do { yield return end; } while(Clock-endingAt<1.65f);
            CheckThat(endingOpen && options.Count==2 && options[0].Id=="closeEnding","private ending");
            InspectScoreClock(stats);
            Select("photo");
            yield return end;
            CheckThat(PrintingPhoto && PrintedName==null && options[0].Id=="newsBack","photo preview");
            Select("newsBack");
            yield return end;
            CheckThat(endingOpen && !news && PrintCount==0,"unsaved picture released");
            stats.Portraits++;
            InspectScoreClock(stats);
            Select("closeEnding");
            yield return end;
            CheckThat(!endingOpen && options[0].Id=="again" && Wire.Encode(game)==baseline &&
                collected==stickers,"ending changed match state");
            stats.Endings++;
            Select("readSlip");
            yield return end;
            Select("slipRound0");
            yield return end;
            Select("slipWho0");
            yield return end;
            CheckThat(receiptStage==0 && receiptSeat==-1 && receiptOpen,"team receipt");
            Select("closeSlip");
            yield return end;
            stats.Inputs+=game.Players[me].Inputs;
            if(game.Won) stats.Wins++;
            Select("bingo");
            yield return end;
            Select("closeBingo");
            yield return end;
            Select("film"+game.Stage);
            yield return end;
            Select("beat"+(film.Hits.Count-1));
            yield return end;
            string scene=Wire.Encode(film);
            int mark=FilmIndex;
            Select("storeFilm");
            yield return end;
            if(swapPlay!=null) {
                Select("confirmSwap");
                yield return end;
            }
            CheckThat(shelf.Count>0 && shelf[0].Mark==mark && Wire.Encode(shelf[0].Scene)==scene,"marathon save");
            Select("return");
            yield return end;
            CheckThat(Wire.Encode(game)==baseline,"recording changed a tournament");
            if(marathonTurns && stats.Runs%2==0) {
                var previous=game;
                turnRunSeed=TournamentSeed(stats.Runs+1);
                Select("again");
                yield return end;
                CheckThat(game!=previous && page==Page.Game && game?.Turn!=null && game.Phase==Phase.Draw &&
                    !automatic && !turnJournal.Pinned && !turnGuide && film==null && !menu && game.Turn.Draws==0 &&
                    game.Players[me].Inputs==0,"fresh match after replay");
                stats.Rematches++;
                stats.Runs++;
                stats.Log("");
                yield break;
            }
            Select("exit");
            yield return end;
            Select("shelf");
            yield return end;
            Select("saved0");
            yield return end;
            CheckThat(FilmIndex==mark && Wire.Encode(film)==scene && game==null,"marathon restore");
            Select("return");
            yield return end;
            Select("leaveShelf");
            yield return end;
            CheckThat(page==Page.Home && film==null && !menu,"home between tournaments");
            stats.Runs++;
            stats.Log("");
        }

        IEnumerator CheckMarathon()
        {
            CheckThat(int.TryParse(Arg("minutes"),out int minutes) && minutes>=1 && minutes<=360,"marathon duration");
            Application.targetFrameRate=60;
            PracticeRate=1;
            marathonTurns=Arg("turnmarathon")=="yes";
            coaching=marathonTurns;
            var stats=new RunStats();
            do {
                uint seed=TournamentSeed(stats.Runs);
                if(!marathonTurns) {
                    yield return WatchTournament(seed,stats);
                    continue;
                }
                soloSpeed=2-stats.Runs%3;
                feedback=2-(stats.Runs/2)%3;
                showHands=true;
                if(page!=Page.Game || game==null) {
                    selected=(stats.Runs/2)%4;
                    nightMode=bossTrial=false;
                    shiftLevel=0;
                    turnRunSeed=seed;
                    Practice(seed);
                }
                yield return WatchTurnTournament(stats);
            } while(stats.Elapsed<60*minutes);
            CheckThat(stats.Endings==stats.Runs && stats.Portraits==stats.Runs,"comic and photo for every finish");
            if(marathonTurns) {
                CheckThat(stats.Inputs==stats.ManualTurns+stats.AutomaticTurns && stats.ManualTurns>=stats.Runs &&
                    stats.Rematches==(stats.Runs+1)/2,"match input and restart totals");
                Debug.Log("FESTIVAL_TURN_MARATHON_OK games="+stats.Runs+" manual="+stats.ManualTurns+
                    " auto="+stats.AutomaticTurns+" reviewed="+stats.ReviewedTurns+" duets="+stats.DuetHits+
                    " paused="+stats.StoppedRuns+" rematches="+stats.Rematches);
            }
            stats.Log("_OK");
        }
    }
}
#endif
