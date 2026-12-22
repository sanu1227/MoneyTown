#if FESTIVAL_PROBE
using UnityEngine;
using UnityEngine.UI;
using C=Sillyeok.NightCatalog;

namespace Sillyeok
{
    public sealed partial class FestivalGame
    {
        bool? testHoldHands;
        readonly Text[] seatNames=new Text[4],seatRates=new Text[4];
        readonly Text[,] seatAmounts=new Text[4,2];
        readonly int[,] seatDraws=new int[4,3];
        readonly Text[] seatBoasts=new Text[4],seatReason=new Text[4];
        readonly Text[] seatRoles=new Text[4],seatCardNotes=new Text[4];
        readonly Text[,] seatOpposites=new Text[4,2];
        Text groupResult;
        int stripChecks,stripHands,stripSides,stripBoth,stripRateMask;

        void ClearStripSamples()
        {
            sampledWarning=sampledVerdict=sampledCertain=sampledHalf[0]=sampledHalf[1]=null;
            groupResult=null;
            System.Array.Clear(seatReason,0,seatReason.Length);
            System.Array.Clear(seatOpposites,0,seatOpposites.Length);
            System.Array.Clear(seatBoasts,0,seatBoasts.Length);
            System.Array.Clear(seatRoles,0,seatRoles.Length);
            System.Array.Clear(seatCardNotes,0,seatCardNotes.Length);
            System.Array.Clear(seatNames,0,seatNames.Length);
            System.Array.Clear(seatRates,0,seatRates.Length);
            System.Array.Clear(seatAmounts,0,seatAmounts.Length);
            for(int i=0;i<4;i++) for(int j=0;j<3;j++) seatDraws[i,j]=-1;
        }

        void CheckStripLabel(Text t,string text)
        {
            CheckThat(t!=null && t.isActiveAndEnabled && t.text==text && t.cachedTextGenerator.lineCount==1 &&
                t.cachedTextGenerator.characterCountVisible>=text.Length && t.cachedTextGenerator.fontSizeUsedForBestFit>=17,
                "strip legibility "+text+" shown "+(t==null?"none":t.text+" / "+t.cachedTextGenerator.fontSizeUsedForBestFit));
        }

        void CheckTurnStrip()
        {
            var flow=visibleTurn;
            for(int seat=0;seat<game.Count;seat++) {
                bool receipt=flow.Hits(seat)>0 && (showHands && !revealHands || !game.Picking);
                bool candidates=game.Picking && !receipt && OnNight;
                CheckThat(candidates==(seatRates[seat]!=null),"one strip mode per seat");
                if(candidates) {
                    var kit=Trip.Kits[seat];
                    int mask=kit.Cards(Trip.Boss),count=C.Bits(mask);
                    int col=0;
                    for(int slot=1;slot<=10;slot++) if((mask&(1<<slot))!=0)
                        CheckThat(seatDraws[seat,col++]==kit.CardCode(slot,Trip.Recipes),"pending card "+seat+"/"+slot);
                    for(;col<3;col++) CheckThat(seatDraws[seat,col]==-1,"no spare card");
                    CheckStripLabel(seatRates[seat],count==3?"각 1/3":count==2?"각 50%":"100%");
                    if(count==1) CheckStripLabel(seatNames[seat],C.Label(seatDraws[seat,0]));
                    else CheckThat(seatNames[seat]==null,"no stale last item");
                    stripHands++;
                    stripRateMask|=1<<count;
                } else CheckThat(seatDraws[seat,0]==-1,"closed hand");
                for(int side=0;side<2;side++) {
                    int amount=side==1?flow.Team(seat):flow.Foe(seat);
                    Text t=seatAmounts[seat,side];
                    if(receipt && amount!=0) {
                        CheckStripLabel(t,(side==1?"팀 ":"적 ")+Plus(amount));
                        stripSides++;
                    } else CheckThat(t==null,"no early hit total");
                }
                if(seatAmounts[seat,0]!=null && seatAmounts[seat,1]!=null) {
                    var first=seatAmounts[seat,0];
                    var second=seatAmounts[seat,1];
                    bool mixed=(flow.Team(seat)>0)==(flow.Foe(seat)>0);
                    CheckThat((first.color!=second.color)==mixed,"independent ally and rival signs");
                    CheckThat(first.rectTransform.position.x<second.rectTransform.position.x,"opponent first");
                    stripBoth++;
                }
                stripChecks++;
            }
        }
    }
}
#endif
