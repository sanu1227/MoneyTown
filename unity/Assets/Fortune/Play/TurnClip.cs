#if FESTIVAL_PROBE
using System.Collections;
using UnityEngine;

namespace Sillyeok
{
    public sealed partial class FestivalGame
    {
        bool recordingTurns;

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
                Shot("shot"+movieFrame.ToString("D4"));
                WriteBed(melody,rhythm);
            }
            movieFrame=-1;
            CheckThat(started && inputs==4 && crew==15 && black && gifts==2 && duets==3 && misfires==5 &&
                game.Team==1 && game.Enemy==0 && Replay && !coaching,"full match to last hit");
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
