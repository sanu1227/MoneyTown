#if FESTIVAL_PROBE
using System.Collections;
using UnityEngine;
using C=Sillyeok.NightCatalog;

namespace Sillyeok
{
    public sealed partial class FestivalGame
    {
        // The first eight cuts use the same route decks as PartProbe and
        // ToyBreakProbe. The remaining three are unedited practice wins.
        // All stamps, enemy targets, sources and landing times come from play.
        static Match ImpactNight(int run)
        {
            bool street=run>=20;
            if(street) run-=20;
            var bag=new NightRoutes(street?10751u:2351u);
            for(int i=0;i<run;i++) bag.Next();
            uint seed=(uint)(street?71020+51*run:29834+37*run);
            return Match.ForNight(seed,new[]{0,1,2,3},bag.Next(),31).WithTurns(true,run%3);
        }

        int BreakCueAt(HitBeat beat,bool group,out int fallen)
        {
            var pack=Trip.Pack;
            int unit=FallenUnit(beat);
            CheckThat(unit>=0,"undefeated target");
            fallen=0;
            for(int i=0;i<pack.Count;i++)
                if(pack.Down[i]==beat.Hit.At && pack.Lane[i]>=0) fallen|=1<<i;
            CheckThat(group?C.Bits(fallen)>1:unit!=pack.Trail[beat.Index].To,"wrong break target");
            return FirstToyFloor+(int)RivalImpact.Agent(Trip.UnitArt(unit));
        }

        IEnumerator RecordImpacts()
        {
            var end=new WaitForEndOfFrame();
            // Fireworks, balloon, frost, electricity, two-family form, special order.
            int[] runs={43,6,24,43,6,1,21,37};
            int[] items={224,200,248,88,233,448};
            uint[] bosses={42262,39667,37591};
            int[] ticks={16821,8032,15295,12215,1931,17997,5140,4208,792,1041,2452};
            int start=Notes.Shifts,seen=0,frame=0;
            const int frames=28*MovieFps,step=MovieFps/Frame.Rate;
            BeginRecording(frames,out var melody,out var rhythm);
            me=selected=2; automatic=network=false; showHands=true;
            local=null; soloSpeed=0; recordingTurns=true;
            cueCounts=new int[tones.Length];
            for(int cut=0;cut<ticks.Length;cut++) {
                bool item=cut<items.Length;
                int stage=cut-runs.Length;
                nightMode=stage<0;
                var match=nightMode?ImpactNight(runs[cut]):null;
                var practice=nightMode?null:new PracticeRound(bosses[stage],me,turns:true,level:0);
                game=nightMode?match.State:practice.State;
                Go(Page.Game);
                turnJournal.Reset();
                int length=(nightMode?2:4)*MovieFps;
                int lead=nightMode?12:22;
                int cue=-1,prior=0,onset=-1,fallen=0;
                for(int f=0;f<length;f++,frame++) {
                    movieFrame=frame;
                    int target=ticks[cut]-lead+f/step;
                    // Crew picking pauses the combat clock for nine steps
                    // per turn. Detect consecutive stalls, never total waits.
                    int idle=0;
                    while(game.Now<target) {
                        int before=game.Now;
                        CheckThat(idle<2*Frame.Rate && game.Phase!=Phase.Result,"missing scene "+cut+" at "+before);
                        if(nightMode) {
                            if(game.Picking) for(int i=0;i<4;i++) match.Stamp(i,game.Turn.Id,5+i);
                            match.Tick();
                        } else StepPractice(practice);
                        idle=game.Now>before?0:idle+1;
                    }
                    turnJournal.Observe(game);
                    displayAt=Clock-(f%step)/(float)MovieFps;
                    if(f==lead*step) {
                        var beat=new HitBeat(game,game.Now);
                        var h=beat.Hit;
                        CheckThat(h!=null && h.At==ticks[cut] && h.To<0 && h.From>=0 &&
                            beat.Damaging && !beat.Recap,"impact timeline "+cut);
                        float delay=HitBeat.Flight;
                        if(item) {
                            int part=PartSource(h);
                            CheckThat(part==items[cut],"wrong item "+part+" cut "+cut);
                            cue=FirstPartCue+PartImpact.Family(part);
                        } else if(nightMode) {
                            cue=BreakCueAt(beat,cut==items.Length,out fallen);
                            delay+=beat.Freeze;
                        } else {
                            CheckThat(Replay && beat.Finisher && game.Stage==stage && game.Enemy==0,"boss "+stage);
                            cue=FirstRivalFloor+stage;
                            delay+=beat.Freeze+HitBeat.ToFloor;
                        }
                        prior=cueCounts[cue];
                        onset=lead*step+Mathf.CeilToInt(delay*step);
                    }
                    yield return end;
                    if(cue>=0 && f<=onset+step) {
                        int expected=prior+(f<onset?0:1);
                        CheckThat(cueCounts[cue]==expected,"impact audio cut "+cut+" frame "+f+" want "+onset);
                        if(f==onset+step) {
                            bool printed=item?shownPart==items[cut]:nightMode?
                                (toyPrints&fallen)==fallen:shownLanding==stage;
                            CheckThat(printed,"impact art "+cut);
                            seen|=1<<cut;
                        }
                    }
                    CheckThat(!menu && !turnGuide && game.Phase!=Phase.Result,"uninterrupted impact "+cut);
                    Shot("shot"+movieFrame.ToString("D4"));
                    WriteBed(melody,rhythm);
                }
            }
            movieFrame=-1;
            cueCounts=null;
            float peak=0;
            foreach(float value in mix) peak=Mathf.Max(peak,Mathf.Abs(value));
            CheckThat(peak>.02f && peak<1,"impact mix peak "+peak);
            CheckThat(frame==frames && seen==(1<<ticks.Length)-1 && Notes.Shifts==start,"impact recording");
            SaveMix();
            Debug.Log("FESTIVAL_IMPACTCLIP_OK frames="+frame+" gear="+items.Length+" defeats="+
                (runs.Length-items.Length)+" finishes="+bosses.Length+" synced="+C.Bits(seen)+" peak="+peak.ToString("F4"));
        }
    }
}
#endif
