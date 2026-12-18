#if FESTIVAL_PROBE
using System.Collections;
using UnityEngine;

namespace Sillyeok
{
    public sealed partial class FestivalGame
    {
        int chimesPlayed;
        IEnumerator CheckChorus()
        {
            var end=new WaitForEndOfFrame();
            var chosen=selected;
            int level=feedback;
            selected=0;
            Practice(117u);
            PracticeRate=0;
            displayAt=Clock+30;
            while(game.Phase==Phase.Draw) local.Tick();
            SendCheer(1);
            yield return end;
            CheckThat(Chorus.Read(game,1,Present).Count==1,"first to laugh");
            for(int i=0;i<12;i++) local.Tick();
            yield return end;
            CheckThat(Chorus.Read(game,1,Present).Count>=2 && lastChorus[0]>0,"practice companion joins");
            Shot("chorus-friends");

            for(int cue=1;cue<=4;cue++) {
                Practice(117u);
                var match=new Match(117u,0,1,2,3);
                local=null;
                game=match.State;
                displayAt=Clock+30;
                feedback=cue==4?0:2;
                while(game.Phase==Phase.Draw || game.Age<14) match.Tick();
                yield return end;
                CheckThat(match.React(0,cue),"lead cheer");
                int start=game.Now;
                yield return end;
                int before=chimesPlayed;
                for(int i=0;i<5;i++) match.Tick();
                CheckThat(match.React(1,cue),"second cheer");
                if(cue==1) {
                    CheckThat(match.React(2,3) && match.React(3,3),"simultaneous different cheers");
                } else if(cue!=2) {
                    CheckThat(match.React(2,cue),"third cheer");
                    if(cue==4) CheckThat(match.React(3,cue),"fourth cheer");
                }
                yield return end;
                var group=Chorus.Read(game,cue,Present);
                int total=cue==1?2:cue;
                CheckThat(group.Count==total && lastChorus[cue-1]==start+5,"all voices are counted");
                CheckThat(chimesPlayed==before+(cue==1?2:1),"chime exactly once per group");
                for(int i=0;i<2;i++) match.Tick();
                yield return end;
                Shot("chorus-"+cue);
                if(cue==2) CheckThat(match.React(3,cue),"late voice enters");
                yield return end;
                CheckThat(chimesPlayed==before+(cue==1?2:1),"held pose and late join stay quiet");
                while(game.Now<start+Frame.CheerTicks) match.Tick();
                yield return end;
                CheckThat(balloons[0].width==0 && balloons[1].width>0,"first speaker expires first");
                while(game.Now<start+Frame.CheerTicks+7) match.Tick();
                yield return end;
                for(int i=0;i<4;i++) CheckThat(balloons[i].width==0,"all expired");
            }
            PracticeRate=1;
            selected=chosen;
            feedback=level;
            Debug.Log("FESTIVAL_CHORUS_OK 4 cues, 2 pairs, 3 and 4, expiry, one chime, companion");
        }
    }
}
#endif
