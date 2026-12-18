#if FESTIVAL_PROBE
using System.Collections;
using UnityEngine;

namespace Sillyeok
{
    public sealed partial class FestivalGame
    {
        IEnumerator CheckLandings()
        {
            var end=new WaitForEndOfFrame();
            int old=selected,level=feedback,falls=0,contacts=0;
            bool quiet=silent,friend=false;
            selected=0;
            silent=false;
            PracticeRate=0;
            for(int run=0;run<2;run++) {
                uint seed=FindSeed(run==0);
                Practice(seed);
                displayAt=Clock+90;
                while(game.Phase!=Phase.Result && game.Now<7400) {
                    if(game.Latest!=null && game.Latest.At==game.Now) {
                        CheckCaption(game.Latest);
                        contacts++;
                    }
                    if(game.Phase!=Phase.Replay) { local.Tick(); continue; }
                    int target=game.Latest.To;
                    string label=target<0?game.Stage.ToString():"friend";
                    friend|=target>=0;
                    feedback=2;
                    int start=game.Since;
                    while(game.Now<start+2) local.Tick();
                    yield return end;
                    var contact=Body(target);
                    CheckThat(contact.Pose==3 && contact.Lift==0,"contact hold");
                    int hits=voice;
                    while(game.Now<start+7) local.Tick();
                    yield return end;
                    var air=Body(target);
                    CheckThat(voice==hits && air.Lift>20 && air.Pose==3,"silent flight");
                    if(run==0 || target>=0) Shot("air-"+label);
                    while(game.Now<start+10) local.Tick();
                    yield return end;
                    CheckThat(voice==hits+1 && lastFall==game.Latest.At*2 &&
                        (Body(target).Ground-floorContact).sqrMagnitude<.01f,"one landing cue");
                    var first=floorContact;
                    local.Tick();
                    yield return end;
                    CheckThat(first==floorContact && Body(target).Lift>0,"bounce over fixed impact");
                    if(run==0 || target>=0) Shot("floor-"+label);
                    feedback=0;
                    yield return end;
                    CheckThat(Body(target).Pose==3 && Body(target).Tint==Board.White &&
                        Body(target).Lift<air.Lift*.1f && voice==hits+1,"reduced landing");
                    if(run==0 && game.Stage==2) Shot("floor-quiet");
                    feedback=2;
                    while(game.Now<start+13) local.Tick();
                    yield return end;
                    CheckThat(voice==hits+1 && Body(target).Lift==0 && Body(target).Pose==3,"settled before recap");
                    while(game.Now<start+Frame.ReplayTicks-1) {
                        local.Tick();
                        yield return end;
                    }
                    CheckThat(lastFall==game.Latest.At*2+1 && Body(target).Lift==0,"one replay landing");
                    falls++;
                    local.Tick();
                }
                var control=new PracticeRound(seed,0);
                while(control.State.Now<game.Now && control.State.Phase!=Phase.Result) control.Tick();
                CheckThat(game.Phase==Phase.Result && game.Won==(run==0) &&
                    Wire.Encode(control.State)==Wire.Encode(game),"presentation preserved finish");
            }
            CheckThat(falls>=4 && friend,"each opponent and a player landed");
            selected=old;
            feedback=level;
            silent=quiet;
            PracticeRate=1;
            Debug.Log("FESTIVAL_LANDINGS_OK falls="+falls+" captions="+contacts);
        }
    }
}
#endif
