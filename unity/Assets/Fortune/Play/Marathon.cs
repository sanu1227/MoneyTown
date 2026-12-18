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
            public int Runs,Wins,Inputs,Contacts;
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
                    "FESTIVAL_MARATHON{0} seconds={1:F1} games={2} wins={3} contacts={4} inputs={5} frames={6} p95UpperMs={7} over50={8} heapMiB={9:F2} unityMiB={10:F2}",
                    tag,Elapsed,Runs,Wins,Contacts,Inputs,frames,i,longFrames,
                    GC.GetTotalMemory(false)/1048576d,Profiler.GetTotalAllocatedMemoryLong()/1048576d));
            }
        }

        static bool SameContact(Impact a,Impact b) =>
            a==null?b==null:b!=null && a.Root==b.Root && a.Order==b.Order && a.At==b.At &&
            a.From==b.From && a.To==b.To && a.Delta==b.Delta && a.Cause==b.Cause &&
            a.Cue==b.Cue && a.Partner==b.Partner && a.Double==b.Double && a.ChargeBefore==b.ChargeBefore;

        IEnumerator WatchTournament(uint seed,RunStats stats)
        {
            var end=new WaitForEndOfFrame();
            selected=stats.Runs%4;
            var idle=new Match(seed,0,1,2,3);
            Practice(seed);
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
                if(!InFight) continue;
                if(!paused && game.Age>=50) {
                    int stopped=game.Now;
                    Toggle(true);
                    for(int f=0;f<23;f++) yield return end;
                    CheckThat(menu && game.Now==stopped && buffered==0,"solo pause holds the clock");
                    Toggle();
                    paused=true;
                }
                int press=0;
                if(game.Now>=nextPress) {
                    press=1+input++%8;
                    nextPress=game.Now+6;
                }
                CombatInput(press,1+(input+stats.Runs)%4);
                if(game.Now>=nextCall) {
                    SendCheer(1+(input+game.Stage)%4);
                    nextCall=game.Now+83;
                }
                inspecting=game.Age%207>=173;
            }
            CheckThat(paused && game.Players[me].Inputs>0 && game.Won==idle.State.Won &&
                game.Prize==idle.State.Prize && game.Star==idle.State.Star &&
                game.Moments.Count==game.Stage+1,"end of unassisted match");
            for(int i=0;i<Bingo.Count;i++) CheckThat(game.Bingo[i].Equals(idle.State.Bingo[i]),"bingo changed with input");
            for(int i=0;i<=game.Stage;i++) {
                var a=game.Moments[i].Hits;
                var b=idle.State.Moments[i].Hits;
                CheckThat(a.Count==b.Count && roundForecasts[i]!=null && titleForecasts[i]!=null,"results and forecasts");
                for(int j=0;j<a.Count;j++) CheckThat(SameContact(a[j],b[j]),"highlight changed with input");
            }
            var baseline=Wire.Encode(game);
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
            coaching=false;
            var stats=new RunStats();
            do {
                uint seed=unchecked(0x31415927u+(uint)stats.Runs*2654435761u);
                yield return WatchTournament(seed,stats);
            } while(stats.Elapsed<60*minutes);
            stats.Log("_OK");
        }
    }
}
#endif
