using UnityEngine;
using static Sillyeok.Board;
using C=Sillyeok.NightCatalog;
using H=Sillyeok.NightHabit;

namespace Sillyeok
{
    public sealed partial class FestivalGame
    {
        // This is a receipt for one draw. Opening a sheet later must not
        // recalculate it with variants that were picked up afterwards.
        static string DropRate(NightKit k,int slot)
        {
            int hits=NightOutlook.DrawWeight(k,slot,k.Items[slot],out int total);
            return slot==11 || slot<=1?hits+"/"+total:Pct(hits,total);
        }

        static bool UnlikelyDraw(NightKit k,int slot)
        {
            int hits=NightOutlook.DrawWeight(k,slot,k.Items[slot],out int total);
            return hits>0 && 50*hits<total;
        }

        void DrawBadge(NightKit k,int slot)
        {
            bool rare=UnlikelyDraw(k,slot);
            ui.Box(1314,312,191,43,rare?Sun:Ink,7);
            if(rare) ui.Star(new Vector2(1321,315),39,-11,1);
            ui.Words("획득   "+DropRate(k,slot),1327,311,164,43,21,rare?Ink:Milk);
#if FESTIVAL_PROBE
            shownChance=ui.LastDropText;
#endif
        }

        string DropLine(NightKit k,int slot)
        {
            if(slot==1) return C.Part[k.Items[0]]+"  ·  "+C.Part[k.Items[2]];
            if(slot==11) return NameOf(k.Giver)+" 선물   ·   "+DropRate(k,slot);
            return C.Family[k.Items[slot]/C.PerFamily]+"   ·   당첨 "+DropRate(k,slot);
        }

        // Match the single line to the new part, not a permanent ability
        // that was already on the card at the previous stop.
        string DropNote(int seat,NightKit k,int slot)
        {
            if(slot==11 && Trip.Ribbons) {
                int tie=NightRibbon.Id(k);
                if(tie>=0) return "리본   "+NightRibbon.Names[tie];
            }
            if(slot==10) return "보스전 첫 일반 행동";
            if(slot==7 || slot==8) {
                var outlook=new NightOutlook(k);
                return "최종 2세트 이상   "+Pct(outlook.Pair,outlook.Denominator);
            }
            if(HasHabits && slot>=4 && slot<=6) {
                int reply=H.Code(seat,k);
                if(slot==4) return reply<0?"직업병   첫인상 대기":"직업병   "+H.Label(reply);
                int d=H.Department(k,slot);
                if(slot==5) return "직업병   "+HabitPowerRule[d];
                return "직업병   폭주 ×"+H.Multiplier(d,H.Rush)+"   "+H.Rate(d,H.Rush);
            }
            if(slot==3 && k.FormSlot==2) return "첫 스킬 변형 유지";
            return SeeDrop;
        }
        static readonly string[] HabitPowerRule={
            "구간 번호 + 1", "체력 따라 3 또는 7", "첫 수치 + 1 · 최대 8", "합동기 잔량 + 2"
        };

        void RewardArt(int seat,int code,int slot,float x,float y,float w,float approach)
        {
            int hero=game.Players[seat].Hero;
            int family=code/C.PerFamily;
            float left=x+w*.29f,center=x+w*.7f,mid=y+122;
            float hop=feedback==0?0:Hop((game.Age-2*seat)/13f);
            // A two-colour printed ticket. The first and last vertical
            // margins survive the narrowest four-person card.
            ui.Box(x+11,y+66,w-22,111,Tints[family],5,.24f);
            ui.Box(x+15,y+66,w*.45f,111,Colors[hero],12,.25f);
            ui.Line(new Vector2(x+w*.455f,y+174),new Vector2(x+w*.545f,y+71),8,Milk);
            ui.Oval(left,y+165,87,15,Ink,0,.22f);
            bool rare=UnlikelyDraw(Trip.Kits[seat],slot);
            ui.Oval(center,mid,103,103,rare?Sun:White,0,.91f);
            ui.Oval(center,mid,101,101,Tints[family],4,.93f);
            ui.Crew(hero,slot==11?2:0,left,y+168,103,seat%2==1);
            ItemIcon(code,center,mid-4*hop,90+6*hop,false,8*approach-3*hop);
            if(rare) {
                ui.Star(new Vector2(center+39,mid-33),30+9*hop,-12+6*hop,1);
                ui.Star(new Vector2(center-43,mid+29),20+5*hop,14,1);
            }
            if(slot==11 && Trip.Ribbons) {
                int tie=NightRibbon.Id(Trip.Kits[seat]);
                if(tie>=0) Bow(tie,center+32,mid+26,49);
            }
        }
    }
}
