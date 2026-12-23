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
