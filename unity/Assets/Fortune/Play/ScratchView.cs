using UnityEngine;
using static Sillyeok.Board;
using S=Sillyeok.NightScratch;

namespace Sillyeok
{
    public sealed partial class FestivalGame
    {
#if FESTIVAL_PROBE
        int ticketClosed,ticketShown;
#endif
        static string ScratchRate(ScratchNote a) => a.Result>=S.Pass?"10억 분의 1":S.Rate(a.Id,a.Result);

        // The two visible seats are public. Only unfold the stars and
        // show the destination when the combat display reaches contact.
        bool ScratchBanner(HitBeat beat)
        {
            if(!Trip.Scratches || Trip.Key!=ScratchNote.Key || beat.Recap) return false;
            var h=beat.Hit;
            bool moving=h!=null && S.Is(h.Source-1) && beat.Age<15;
            if(!moving && (!Trip.Scratching(game) || Present-game.Latest.At<8)) return false;
            var a=moving?Trip.Scratch:default;
            if(moving && !a.Matches(h)) return false;
            int owner=moving?a.Owner:Trip.ScratchOwner,mate=moving?a.Mate:Trip.ScratchMate;
            bool paid=moving && beat.Landed;
            float open=paid?(feedback>1?Smooth(beat.Age/4):1):0;
            int tint=!paid?Sun:h.Delta==0?Milk:ResultInk(h);
            ui.Badge(419,91,762,94,Ink,14);
            for(int i=0;i<2;i++) {
                int side=i*2-1;
                float x=497+side*(29+open*5);
                ui.Box(x-28,104,56,68,tint,4);
                ui.Oval(x,104,14,14,Ink);
                ui.Oval(x,172,14,14,Ink);
                ui.Oval(x,138,38,38,Ink);
                if(paid && (a.Result==S.Pass || a.Result<S.Stamp && (a.Result&(1<<i))!=0)) {
                    ui.Star(new Vector2(x,138),31+Hop(open)*13,side*(32-24*open),1);
                } else {
                    ui.Words(!paid?"?":a.Result>=S.Stamp?"!":"×",x-19,118,38,40,26,Milk);
                }
            }
            ui.Words(paid?S.Outcome(a.Id,a.Result):S.Title,574,96,202,45,24,tint);
            ui.Words(paid?ScratchRate(a):"첫 할증 대신",574,137,202,38,20,Milk);
            ui.Box(786,108,3,60,Milk,0,.25f);
            ui.Words(RepairPair(owner,mate),804,96,353,43,22,Milk);
            string meter=paid && a.Charge!=0?"   합동기 "+Plus(a.Charge):"";
            ui.Words(paid?CallValue(a.To,a.Delta)+meter:"둘이 긁는 중…",798,135,366,42,25,tint);
#if FESTIVAL_PROBE
            if(paid) ticketShown=a.At;
            else if(!moving) ticketClosed=game.Latest.At;
#endif
            return true;
        }
    }
}
