#if FESTIVAL_PROBE
using System.Collections;
using UnityEngine;

namespace Sillyeok
{
    public sealed partial class FestivalGame
    {
        // Run genuine solo rounds with the draw frozen at each sampled
        // instant. Measure the same number box used by names and subtitles.
        Rect healSymbol;
        IEnumerator CheckArenaNumbers()
        {
            var end=new WaitForEndOfFrame();
            int windows=0,contacts=0,replayed=0,live=0,boss=0,neutral=0;
            int friends=0,opponents=0,faces=0,top=0,far=0,leaps=0;
            float longest=0,widest=0;
            int before=0,after=0,crossed=0,markedAt=-1,kicks=0;
            using var brush=new UnityEngine.UI.VertexHelper();
            var vertices=new System.Collections.Generic.List<UIVertex>();
            int screens=0,healed=0,masked=0,oldMasked=0;
            PracticeRate=0; local=null; network=false; showHands=true;
            for(int run=0;run<10;run++) {
                uint seed=(uint)(run==0?32:run==1?1:run*471+201);
                me=run==0?2:run%4;
                feedback=run<2?2:run%3;
                bossTrial=nightMode=run>=6; trialZone=-1;
                int level=run<2?0:run%Shift.Count;
                var round=nightMode?PracticeRound.BossTrial(seed,me,new NightRoutes(seed+257).Next(),31,true,level,fullRules:true):
                    new PracticeRound(seed,me,turns:true,level:level);
                game=round.State;
                CheckThat(!nightMode || Trip.Boss,"boss practice");
                Go(Page.Game); displayAt=Clock+600;
                int prior=-1,last=-1,shown=0,guard=12000;
                Vector2 offset=default;
                while(game.Phase!=Phase.Result && --guard>0) {
                    StepPractice(round);
                    if((!InFight && !Replay) || game.Picking || game.Latest==null) continue;
                    var beat=new HitBeat(game,game.Now);
                    if(!beat.Landed || beat.Age>12) continue;
                    if(!Replay && (shown>=70 || beat.Age!=0 && beat.Age!=1 && beat.Age!=4 && beat.Age!=7)) continue;
                    if(!Replay) shown++;
                    healSymbol=default;
                    yield return end;
                    if(numberRect.width<=0) continue;
                    var h=beat.Hit;
                    var recipient=Body(h.To);
                    var delta=numberRect.center-recipient.Chest;
                    var key=h.At*2+(beat.Recap?1:0);
                    if(beat.Thrown && h.To>=0 && (slideEndX<220 || slideEndX>1380) &&
                        (beat.Age==4 || beat.Age==7 || beat.Age==8))
                        Shot("amount-edge-"+run+"-"+game.Now);
                    if(run==0 && beat.Age==0 && beat.Damaging && h.From==3 && kicks<2)
                        Shot("ink-kick-"+(++kicks));
                    int overlap=ui.CheckTrails(brush,vertices);
                    if((overlap&1)!=0) {
                        before++;
                        if(markedAt!=key) {
                            markedAt=key;
                            if(++crossed<=5) Shot("ink-gap-"+crossed);
                        }
                    }
                    if((overlap&2)!=0) after++;
                    if(key!=prior) contacts++;
                    else if(last+1==game.Now) {
                        float jump=Vector2.Distance(delta,offset);
                        widest=Mathf.Max(widest,jump);
                        if(jump>110) {
                            if(++leaps<=12) Debug.Log("FESTIVAL_AMOUNT_LEAP run="+run+" frame="+game.Now+" victim="+h.To+
                                " age="+beat.Age+" last="+offset+" now="+delta+" chest="+recipient.Chest+
                                " launch="+beat.Thrown+" end="+slideEndX+" compact="+smallAmount+" damage="+h.Delta);
                        }
                    }
                    prior=key; last=game.Now; offset=delta;
                    windows++;
                    if(beat.Recap) replayed++;
                    if(Replay && !beat.Recap) live++;
                    if(OnNight) boss++;
                    if(h.Delta==0) neutral++;
                    if(delta.magnitude>235) far++;
                    longest=Mathf.Max(longest,delta.magnitude);
                    bool obscured=false;
                    if(healSymbol.width>0) {
                        CheckThat(h.Delta>0,"cross without healing");
                        healed++;
                    }
                    for(int i=0;i<game.Count;i++) {
                        if(numberRect.Overlaps(GaugeBody(i))) { friends++; obscured=true; }
                        var f=cast[i];
                        var face=f.Ground-Vector2.up*(f.Lift+f.Size*.67f);
                        float r=f.Size*.205f;
                        var head=new Rect(face.x-r,face.y-r,2*r,2*r);
                        if(head.Overlaps(numberRect)) faces++;
                        if(healSymbol.width>0) {
                            if(head.Overlaps(healSymbol)) masked++;
                            if(head.Contains(recipient.Chest+Vector2.down*(recipient.Size*.15f))) oldMasked++;
                        }
                        if(head.yMin+arenaMotion.y<156 && head.xMax>355 && head.xMin<1170) top++;
                    }
                    if(numberRect.Overlaps(GaugeBody(BossSlot))) { opponents++; obscured=true; }
                    if(obscured && screens<3) Shot("amount-hit-"+(screens++));
                    if(beat.Finisher && beat.Recap && beat.Age>=7 && beat.Age<7.5f && screens<5) Shot("amount-recap-"+screens++);
                    if(run==0 && beat.Finisher && !beat.Recap && (beat.Age==0 || beat.Age==4 || beat.Age==6 || beat.Age==9))
                        Shot("amount-self-"+game.Stage+"-"+beat.Age);
                }
                CheckThat(guard>0,"end practice "+run);
            }
            Debug.Log("FESTIVAL_HEAL_SIGNS samples="+healed+" formerCenters="+oldMasked+" overlaps="+masked);
            CheckThat(healed>50 && masked==0,"keep healing cross off faces");
            Debug.Log("FESTIVAL_BRUSH_GAPS windows="+windows+" crossing="+crossed+" previous="+before+" remaining="+after);
            CheckThat(before>0 && after==0,"leave a gap for the signed hit");
            Debug.Log("FESTIVAL_ARENA_AMOUNTS games=10 frames="+windows+" contacts="+contacts+" recaps="+replayed+
                " live="+live+" bosses="+boss+" neutral="+neutral+" crew="+friends+" foe="+opponents+
                " faces="+faces+" above="+top+" far="+far+" longest="+longest+" leaps="+leaps+" widest="+widest);
            CheckThat(windows>1200 && contacts>180 && replayed>400 && live>150 && boss>350 && neutral>60,
                "amount coverage");
            CheckThat(friends+opponents+faces+top+leaps+far==0,"keep amounts close and the reaction visible");
        }
    }
}
#endif
