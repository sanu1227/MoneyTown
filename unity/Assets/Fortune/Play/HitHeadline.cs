using UnityEngine;
using static Sillyeok.Board;

namespace Sillyeok
{
    public sealed partial class FestivalGame
    {
        // Read the hit that just reached the screen. game.Actor / Cause may
        // already refer to the next player when this headline is drawn.
        static int ResultInk(Impact h)
        {
            if(h.Delta==0) return Slate;
            return (h.To<0)==(h.Delta<0)?Aqua:Coral;
        }

        string PlayName(Impact h)
        {
            if(ClauseHit(h)) return ClauseTicket.Names[game.Turn.Stub-ClauseTicket.First];
            if(HasRibbon(h)) return RibbonHitName(h);
            if(h.Tape>0 || h.Combo>0 || h.Source>0) return DamageLabel(h);
            if(h.Partner>=0) return DamageLabel(h);
            if(h.Cause==Technique.Coin) return h.To<0?"뒷면!":"앞면!";
            if(h.Cause==Technique.Overtime) return "마지막 한 방";
            if(h.Double) return "두 배!";
            if(h.Cause!=Technique.Basic) return Technique.Name(h.Cause);
            if(h.Delta>0) return h.To<0?"적 회복!":h.From==h.To?"자가 회복":"회복";
            if(h.Order==0 && h.Verb>=5 && h.Verb<5+Gestures.Length) return Gestures[h.Verb-5];
            return "일격";
        }

        void HitHeadline(HitBeat beat)
        {
            var h=beat.Hit;
            string actor=h.Cause==Technique.Overtime?"끝장 추첨":h.Partner>=0?Pair(h.From,h.Partner):SideName(h,true);
            string action=PlayName(h);
            bool multi=Street && Trip.Pack.Trail[beat.Index].Spill!=0;
            string to=StrikeTarget(h);
            string value=Cancelled(h) && h.Delta==0?"0":OnNight?StrikeValue(h):Roster.Change(h);
            if(multi) value="총 "+value;
            string warning=h.To<0 && h.Delta>0?"적 회복":h.Blunder?h.From==h.To?"자폭":"오발":null;
            if(warning!=null && action!="적 회복!") action+="  "+warning+"!";
            if(h.Order>0) action=(h.Order+1)+"연쇄  "+action;
            int tone=ResultInk(h);
            ui.Badge(417,89,766,61,Ink,11);
            ui.Box(424,95,223,49,Sun,9);
            ui.Words(actor,439,93,192,49,25,Ink);
            ui.Words(action,655,93,235,49,24,warning!=null?Coral:h.Order>0?Sun:White);
            for(int i=0;i<2;i++) {
                var p=new Vector2(914+i*14,119);
                ui.Line(p+new Vector2(-10,-11),p,6,tone);
                ui.Line(p,p+new Vector2(-10,11),6,tone);
            }
            ui.Box(941,95,235,49,tone,9);
            int digits=value.Length>=4?82:67;
            ui.Words(to,956,93,199-digits,49,24,Ink);
            ui.Words(value,1161-digits,92,digits,51,29,Ink);
            if(h.Tape>0) TapeHeadline(beat);
            else if(HasRibbon(h)) RibbonHeadline(h);
            else if(HasTram(h)) TransferHeadline(h);
            else if(HasPair(h)) PairHeadline(beat);
#if FESTIVAL_PROBE
            headlineShown=h;
#endif
        }
    }
}
