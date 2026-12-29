#if FESTIVAL_PROBE
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace Sillyeok
{
    public sealed partial class FestivalGame
    {
        int drawnTicket,printedHoles;
        Text pressCaption;

        // Inspect live text, including the persistent order and crew strip.
        // A sealed face must not give its result away elsewhere in the HUD.
        int RevealLabels(string fragment)
        {
            int count=0;
            foreach(var label in GetComponentsInChildren<Text>())
                if(label.isActiveAndEnabled && label.color.a>.5f && label.text.Contains(fragment)) count++;
            return count;
        }
        bool RevealText(string fragment) => RevealLabels(fragment)>0;

        IEnumerator CheckDelayedTickets()
        {
            var end=new WaitForEndOfFrame();
            PracticeRate=0; selected=2;
            int faces=0,early=0,late=0,health=0,still=0,roles=0;
            for(int i=0;i<16;i++) {
                bool gold=i<4,signal=!gold && i<10;
                int index=gold?TurnSample.GoldStart+i:signal?TurnSample.SignalStart+2*(i-4):TurnSample.ClauseStart+2*(i-10);
                int code=gold?GoldTicket.First+i:signal?SignalTicket.First+i-4:ClauseTicket.First+i-10;
                int opens=gold?28:29;
                feedback=2;
                PlaySample(index);
                displayAt=Clock+90;
                yield return end;
                CheckThat(game.Picking && local.Stamp(game.Turn.Id,5+i%4),"draw "+code);
                var t=game.Turn;
                int guard=100;
                while(t.Step!=TurnStep.Showing && --guard>0) local.Tick();
                CheckThat(guard>0 && t.Stub==code && game.Now==t.At,"staged face "+code);
                string title=TurnTable.Name(game,code);
                string number=TurnTable.Number(code);
                bool proxy=code==GoldTicket.Double;
                bool shows=proxy || code==GoldTicket.Owner || i==5 || i==11;
                for(int at=0;at<opens-1;at++) local.Tick();
                int tick=game.Now,roll=game.Roll;
                for(int mode=2;mode>=0;mode--) {
                    feedback=mode;
                    yield return end;
                    bool sealedFace=mode!=0;
                    bool named=RevealText(title);
                    bool role=proxy && RevealText("대역");
                    if(shows && mode==2) Shot("reveal-event-wait-"+code);
                    if(proxy && mode==0) Shot("reveal-event-still");
                    if(shows && mode==2) {
                        Select("turnGuide"); yield return end;
                        CheckStripLabel(summaryNote,"닫으면 추첨이 이어집니다.");
                        CheckSummaryRules();
                        Select(gold?"turnGold":signal?"turnSignals":"turnClauses"); yield return end;
                        CheckThat(!RevealText("이번 판에 뽑음") && !RevealText("이번 모험에 등장"),"no stamp before reveal");
                        Select("turnBase"); yield return end;
                        CheckThat(RevealText("추첨 중") && !RevealText(number+"   "+title),"recent tickets stay closed");
                        Select("turnGuide"); yield return end;
                        CheckThat(!turnGuide && game.Now==tick && !RevealText(title),"resume before reveal");
                    }
                    if(sealedFace) {
                        if(named || role || gold && RevealText(number)) early++;
                        if(t.TeamChange!=0) {
                            if(!healthCaption.text.EndsWith((game.Team-t.TeamChange)+" / "+game.MaxTeam)) early++;
                            health++;
                        }
                    } else {
                        CheckThat(named && (!proxy || role),"direct reveal "+code);
                        still++;
                    }
                    if(proxy) roles++;
                }
                feedback=2;
                CheckThat(game.Now==tick && game.Roll==roll,"reveal does not advance or redraw "+code);
                local.Tick();
                yield return end;
                CheckThat(game.Now==t.At+opens && t.Stub==code && game.Roll==roll,"open on cue "+code);
                if(!RevealText(title) || !RevealText(number) || proxy && !RevealText("대역")) late++;
                CheckThat(healthCaption.text.EndsWith(game.Team+" / "+game.MaxTeam),"opened health "+code);
                if(shows) Shot("reveal-event-open-"+code);
                faces++;
            }
            Debug.Log("FESTIVAL_REVEAL_TIMES faces="+faces+" early="+early+" late="+late+
                " health="+health+" roles="+roles+" still="+still);
            CheckThat(faces==16 && early==0 && late==0 && health>0 && roles==3 && still==16,"special result timing");
        }

        void CheckPunchStrip()
        {
            int[] taps={0,32,76,132,200,280};
            for(int i=0;i<taps.Length;i++) {
                float at=TicketPress.Beat(i);
                CheckThat(Mathf.RoundToInt(at*1000)==taps[i] && TicketPress.Holes(at-.0001f)==i &&
                    TicketPress.Holes(at)==i+1,"stamp and sound onset "+i);
            }
            const float w=DuoArt.PressWidth,h=DuoArt.PressHeight;
            using var mesh=new VertexHelper();
            var art=new DuoArt(mesh,new Rect(0,0,w,h),255,w,h);
            UIVertex vertex=default;
            int peak=0,samples=0;
            for(int ms=0;ms<TurnTable.Spin*1000/Frame.Rate;ms++) {
                float seconds=ms/1000f;
                int n=TicketPress.Holes(seconds);
                CheckThat(n>=1 && n<=6,"punch count");
                for(int variant=0;variant<2;variant++) {
                    mesh.Clear();
                    art.PressStrip(n,seconds,variant==1);
                    CheckThat(mesh.currentIndexCount>0 && mesh.currentIndexCount%3==0,"ticket strip indices");
                    peak=Mathf.Max(peak,mesh.currentVertCount);
                    for(int j=0;j<mesh.currentVertCount;j++) {
                        mesh.PopulateUIVertex(ref vertex,j);
                        var p=vertex.position;
                        if(!(Mathf.Abs(p.x)<=w*.5f && Mathf.Abs(p.y)<=h*.5f))
                            CheckThat(false,"ticket strip bounds "+ms+" "+p);
                    }
                    samples++;
                }
            }
            CheckThat(samples==700 && peak<=320,"ticket punch vertices "+peak);
            Debug.Log("FESTIVAL_PUNCH_STRIP_OK taps=6 samples="+samples+" peak="+peak);
        }

        float printedAt;

        IEnumerator CheckTicketInk()
        {
            var end=new WaitForEndOfFrame();
            int views=0,still=0,sealedSlips=0,maxVertices=0,old=feedback;
            int stamped=0;
            CheckPunchStrip();
            int[] counts={1,2,3,4,5,5,6};
            var box=new Rect(0,0,1600,620);
            using(var mesh=new VertexHelper()) {
                var art=new DuoArt(mesh,box,255,1600,620);
                foreach(int code in new[]{1,5,9,201}) {
                    for(int tick=0;tick<TurnTable.Duration(code);tick++) {
                        mesh.Clear();
                        art.TicketArt(code,tick,Board.Sun);
                        maxVertices=Mathf.Max(maxVertices,mesh.currentVertCount);
                        if(tick==17) CheckThat(mesh.currentVertCount>0,"missing ticket mesh "+code);
                    }
                }
            }
            CheckThat(maxVertices<4096,"ticket vertex count "+maxVertices);
            for(int i=0;i<TurnTable.Rare+BlackTicket.Count;i++) {
                int code=i<TurnTable.Rare?i+1:BlackTicket.First+i-TurnTable.Rare;
                feedback=2;
                PlaySample(i<TurnTable.Rare?i:TurnSample.BlackStart+i-TurnTable.Rare);
                displayAt=Clock+90;
                yield return end;
                CheckThat(game.Picking && local.Stamp(game.Turn.Id,5+i%4),"stamp for "+code);
                int guard=40,spin=cueCounts[SpinCue];
                while(game.Turn.Step!=TurnStep.Showing && --guard>0) {
                    local.Tick();
                    if(game.Turn.Step!=TurnStep.Spinning) continue;
                    int tick=game.Now-game.Turn.At;
                    if(i!=0 && tick!=2 && !(tick==3 && i<4)) continue;
                    yield return end;
                    int expected=counts[tick];
                    CheckThat(drawnTicket==0 && printedHoles==expected && game.Turn.Stub==0 &&
                        cueCounts[SpinCue]==spin+1,"sealed ticket and one roll "+code+"/"+tick+" holes="+printedHoles);
                    CheckStripLabel(pressCaption,"추첨 중");
                    CheckThat(pressCaption.cachedTextGenerator.fontSizeUsedForBestFit>=25,"ticket label");
                    if(tick==2) sealedSlips++;
                    if(tick==3 && i<4) {
                        CheckThat(stampUnderFoot==i && game.Turn.Picks[me]==5+i,
                            "show my stamped card "+i+" before a result");
                        stamped|=1<<i;
                        Shot("press-foot-"+i);
                    }
                    if(i!=0) continue;
                    Shot("press-"+tick);
                    if(tick==4) {
                        for(int mode=1;mode>=0;mode--) {
                            feedback=mode;
                            yield return end;
                            CheckThat(printedHoles==(mode==0?0:expected) && stampUnderFoot<0 && drawnTicket==0 && game.Turn.Stub==0 &&
                                cueCounts[SpinCue]==spin+1,"quiet press "+mode);
                            Shot("press-quiet-"+mode);
                        }
                        feedback=2;
                    }
                }
                CheckThat(guard>0 && game.Turn.Stub==code,"reel number "+code);
                for(int at=1;at<=TurnTable.Duration(code)-2;at++) {
                    local.Tick();
                    if(at!=1 && at!=8 && at!=17 && at!=26 && at!=TurnTable.Duration(code)-2) continue;
                    yield return end;
                    CheckThat(printedHoles<0 && stampUnderFoot<0,"punch and print disappear at reveal");
                    for(int j=0;j<game.Count;j++)
                        CheckThat(nameplates[j].yMin>=TicketBottom && nameplates[j].yMax<=728,
                            "name under ticket "+code+" / "+at+" / "+j+" "+nameplates[j]);
                    if(Street) {
                        for(int j=0;j<Trip.Units;j++) if(unitBars[j].width>0)
                            CheckThat(unitBars[j].yMin>=TicketBottom,"gauge under ticket "+code+"/"+j);
                        for(int j=0;j<roadSignCount;j++)
                            CheckThat(roadSigns[j].yMin>=TicketBottom,"sign under ticket "+code+"/"+j+" at "+at+" "+roadSigns[j]);
                    }
                    if(at==1 || at>26) continue;
                    CheckThat(drawnTicket==code && printedAt==at,"visible paper "+code+"/"+at+" got "+drawnTicket+"/"+printedAt);
                    if(code==1 || code==3 || code==5 || code==7 || code==9 || code==11 || code==201 ||
                        code==204 || code==208 || code==211 || code==212) Shot("print"+code+"-"+at);
                    views++;
                    if(at==26) {
                        for(int level=1;level>=0;level--) {
                            feedback=level;
                            yield return end;
                            CheckThat(level==0?drawnTicket==0:drawnTicket==code && printedAt==17,"motion level "+level);
                            if(code==5 || code==211) Shot("quiet"+code+"-"+level);
                            still++;
                        }
                        feedback=2;
                    }
                }
            }
            CheckThat(sealedSlips==24,"covered spins "+sealedSlips);
            CheckThat(stamped==15,"all four prints visible during spin");
            Debug.Log("FESTIVAL_TICKET_FOOT_OK stamped=4 sealed="+sealedSlips+" quiet=2");
            sample=null;
            feedback=old;
            Debug.Log("FESTIVAL_TICKET_INK_OK sealed="+sealedSlips+" views="+views+" quiet="+still+" vertices="+maxVertices);
        }
    }
}
#endif
