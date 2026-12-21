#if FESTIVAL_PROBE
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace Sillyeok
{
    public sealed partial class FestivalGame
    {
        int drawnTicket;
        float printedAt;

        IEnumerator CheckTicketInk()
        {
            var end=new WaitForEndOfFrame();
            int views=0,still=0,sealedSlips=0,maxVertices=0,old=feedback;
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
                int guard=40;
                while(game.Turn.Step!=TurnStep.Showing && --guard>0) {
                    local.Tick();
                    if(game.Turn.Step==TurnStep.Spinning && game.Now==game.Turn.At+2) {
                        yield return end;
                        CheckThat(drawnTicket==0,"no early result "+code);
                        sealedSlips++;
                    }
                }
                CheckThat(guard>0 && game.Turn.Stub==code,"reel number "+code);
                for(int at=1;at<=TurnTable.Duration(code)-2;at++) {
                    local.Tick();
                    if(at!=1 && at!=8 && at!=17 && at!=26 && at!=TurnTable.Duration(code)-2) continue;
                    yield return end;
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
            sample=null;
            feedback=old;
            Debug.Log("FESTIVAL_TICKET_INK_OK sealed="+sealedSlips+" views="+views+" quiet="+still+" vertices="+maxVertices);
        }
    }
}
#endif
